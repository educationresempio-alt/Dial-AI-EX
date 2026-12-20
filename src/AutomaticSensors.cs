using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace DialEX
{
    internal static class AutomaticSensors
    {
        [StructLayout(LayoutKind.Sequential)]
        struct ServiceStatus
        {
            internal uint Type, State, Accepted, Exit, Detail, Checkpoint, Hint;
            internal int Pid;
            internal uint Flags;
        }
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr OpenSCManager(string host,string database,uint access);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr OpenService(IntPtr manager,string name,uint access);
        [DllImport("advapi32.dll")]
        static extern bool QueryServiceStatusEx(IntPtr service,int level,out ServiceStatus status,int size,out int bytes);
        [DllImport("advapi32.dll")]
        static extern bool CloseServiceHandle(IntPtr handle);
        [DllImport("kernel32.dll")]
        static extern bool GetNamedPipeServerProcessId(SafePipeHandle handle,out int pid);

        // Query status only. The client cannot launch or reconfigure the service.
        internal static int RunningPid()
        {
            IntPtr manager=OpenSCManager(null,null,1);
            if(manager==IntPtr.Zero) return 0;
            IntPtr service=IntPtr.Zero;
            try
            {
                service=OpenService(manager,SensorPacket.ServiceName,4);
                if(service==IntPtr.Zero) return 0;
                ServiceStatus status;
                int bytes;
                if(!QueryServiceStatusEx(service,0,out status,Marshal.SizeOf(typeof(ServiceStatus)),out bytes)) return 0;
                return status.State==4 && status.Pid>4 ? status.Pid : 0;
            }
            finally
            {
                if(service!=IntPtr.Zero) CloseServiceHandle(service);
                CloseServiceHandle(manager);
            }
        }

        internal static bool IsReader(Proc p)
        {
            return p.Id>4 && string.Equals(p.Name,"DialEXSensors",StringComparison.OrdinalIgnoreCase) && p.Id==RunningPid();
        }

        static byte[] Receive(PipeStream input,int size,Stopwatch timer)
        {
            var bytes=new byte[size];
            for(int offset=0;offset<size;)
            {
                int left=8500-(int)timer.ElapsedMilliseconds;
                if(left<=0) throw new TimeoutException();
                var read=input.ReadAsync(bytes,offset,size-offset);
                if(!read.Wait(left) || read.Result==0) throw new EndOfStreamException();
                offset+=read.Result;
            }
            return bytes;
        }

        internal static ThermalFrame Read(string channel,int expectedPid)
        {
            if(expectedPid<=4) throw new InvalidDataException();
            using(var pipe=new NamedPipeClientStream(".",channel,PipeDirection.In,
                PipeOptions.Asynchronous,TokenImpersonationLevel.Anonymous))
            {
                pipe.Connect(1200);
                int actual;
                if(!GetNamedPipeServerProcessId(pipe.SafePipeHandle,out actual) || actual!=expectedPid)
                    throw new InvalidDataException("Identità del lettore sconosciuta.");
                var time=Stopwatch.StartNew();
                int size=BitConverter.ToInt32(Receive(pipe,4,time),0);
                if(size<4 || size>SensorPacket.MaxFrame) throw new InvalidDataException();
                return SensorPacket.Decode(Receive(pipe,size,time),true);
            }
        }

        internal static bool Sample(ThermalFrame frame,int pid)
        {
            try
            {
                var reply=Read(SensorPacket.PipeName,pid);
                if(RunningPid()!=pid) return false;
                frame.AddMissing(reply);
                return true;
            }
            catch(Exception)
            {
                frame.Notes.Add("Servizio dei sensori non raggiungibile. Nuovo tentativo automatico.");
                return false;
            }
        }
    }
}
