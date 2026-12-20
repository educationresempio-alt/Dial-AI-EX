using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace DialEX
{
    // Optional manual reader for a single session.
    internal sealed class SensorSession : IDisposable
    {
        const string Prefix="DialEX-Temperatures-";
        const int MaxFrame=SensorPacket.MaxFrame;
        readonly NamedPipeServerStream pipe;
        Process peer;
        int peerId;
        static SensorSession current;
        internal static bool Active { get { return Volatile.Read(ref current)!=null; } }

        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool GetNamedPipeClientProcessId(SafePipeHandle handle,out int pid);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool GetNamedPipeServerProcessId(SafePipeHandle handle,out int pid);

        SensorSession(string token)
        {
            var acl=new PipeSecurity();
            using(var owner=WindowsIdentity.GetCurrent())
                acl.AddAccessRule(new PipeAccessRule(owner.User,PipeAccessRights.FullControl,AccessControlType.Allow));
            acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid,null),
                PipeAccessRights.ReadWrite,AccessControlType.Allow));
            acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),
                PipeAccessRights.FullControl,AccessControlType.Deny));
            pipe=new NamedPipeServerStream(Prefix+token,PipeDirection.InOut,1,PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous,MaxFrame,128,acl);
        }

        internal static void Open()
        {
            Connect("--thermal-reader",true);
        }

        internal static bool IsReader(int id)
        {
            var session=Volatile.Read(ref current);
            if(session==null || id!=session.peerId) return false;
            try { return session.pipe.IsConnected && !session.peer.HasExited; }
            catch(InvalidOperationException) { return false; }
            catch(System.ComponentModel.Win32Exception) { return false; }
        }

        static void Connect(string mode,bool elevated)
        {
            string token=Guid.NewGuid().ToString("N");
            var session=new SensorSession(token);
            try
            {
                int parent;
                using(var me=Process.GetCurrentProcess()) parent=me.Id;
                var info=new ProcessStartInfo(typeof(SensorSession).Assembly.Location,mode+" "+parent+" "+token) {
                    UseShellExecute=true,WorkingDirectory=Environment.SystemDirectory,WindowStyle=ProcessWindowStyle.Hidden };
                if(elevated) info.Verb="runas";
                var waiting=session.pipe.WaitForConnectionAsync();
                session.peer=Process.Start(info);
                if(session.peer==null || !waiting.Wait(15000))
                    throw new IOException("Il lettore dei sensori non ha risposto.");
                if(!GetNamedPipeClientProcessId(session.pipe.SafePipeHandle,out session.peerId) || session.peer.Id!=session.peerId)
                    throw new IOException("Lettore dei sensori non riconosciuto.");
                if(Interlocked.CompareExchange(ref current,session,null)!=null)
                    throw new InvalidOperationException("Lettore già collegato.");
            }
            catch { session.Dispose(); throw; }
        }

        internal static void Close()
        {
            var old=Interlocked.Exchange(ref current,null);
            if(old!=null) old.Dispose();
        }
        public void Dispose()
        {
            pipe.Dispose();
            if(peer!=null) peer.Dispose();
        }

        internal static void Sample(ThermalFrame frame)
        {
            var session=Volatile.Read(ref current);
            if(session==null) return;
            try
            {
                // A single byte requests one sample. No filenames or user commands cross the pipe.
                session.pipe.WriteByte(1);
                var timer=Stopwatch.StartNew();
                int count=BitConverter.ToInt32(session.Receive(4,timer),0);
                if(count<4 || count>MaxFrame) throw new InvalidDataException();
                var values=SensorPacket.Decode(session.Receive(count,timer));
                frame.AddMissing(values);
            }
            catch(Exception)
            {
                if(Interlocked.CompareExchange(ref current,null,session)==session)
                {
                    session.Dispose();
                    frame.Notes.Add("Lettore protetto disconnesso. Riprova in Configura sensori.");
                }
            }
        }

        byte[] Receive(int size,Stopwatch timer)
        {
            var data=new byte[size];
            for(int offset=0;offset<size;)
            {
                int left=12000-(int)timer.ElapsedMilliseconds;
                if(left<=0) throw new TimeoutException();
                var read=pipe.ReadAsync(data,offset,size-offset);
                if(!read.Wait(left) || read.Result==0) throw new EndOfStreamException();
                offset+=read.Result;
            }
            return data;
        }

#if EX_TESTS
        internal static void ConnectTest() { Connect("--test-reader",false); }
        internal static int TestId { get { return current.peerId; } }
#endif
        internal static int Serve(string[] args)
        {
            int parent,actual;
            Guid key;
            if(args.Length!=3 || !int.TryParse(args[1],NumberStyles.None,CultureInfo.InvariantCulture,out parent) ||
                parent<=0 || !Guid.TryParseExact(args[2],"N",out key)) return 2;
#if EX_TESTS
            bool demo=args[0]=="--test-reader";
#else
            bool demo=false;
#endif
            if(!demo && !SensorSetup.Admin()) return 3;
            using(var client=new NamedPipeClientStream(".",Prefix+key.ToString("N"),PipeDirection.InOut,
                PipeOptions.None,TokenImpersonationLevel.Anonymous))
            {
                client.Connect(5000);
                if(!GetNamedPipeServerProcessId(client.SafePipeHandle,out actual) || actual!=parent) return 4;
                using(var hardware=demo ? null : new HardwareReader(true,false))
                using(var writer=new BinaryWriter(client,Encoding.UTF8,true))
                {
                    while(client.ReadByte()==1)
                    {
                        var frame=new ThermalFrame();
                        if(demo)
                        {
#if EX_TESTS
                            frame.Add(Thermal.Cpu,"A","CPU Package","Test",48);
                            frame.Add(Thermal.Board,"B","System","Test",33);
#endif
                        }
                        else
                        {
                            hardware.Read(frame);
                            if(!frame.Has(Thermal.Cpu) || !frame.Has(Thermal.Board)) ThermalZones.Acpi(frame);
                        }
                        byte[] packet=SensorPacket.Encode(frame);
                        writer.Write(packet.Length);
                        writer.Write(packet);
                        writer.Flush();
                        Thread.Sleep(250);
                    }
                }
            }
            return 0;
        }
    }
}
