#if EX_SERVICE || EX_TESTS
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;

namespace DialEX
{
    // One fixed output per connection. Clients cannot submit commands or paths.
    internal sealed class SensorPublisher : IDisposable
    {
        readonly string channel;
        readonly ManualResetEvent stopping=new ManualResetEvent(false);
        readonly PipeSecurity permissions;
        readonly Thread worker;
        HardwareReader hardware;
        byte[] cached;
        readonly Stopwatch age=new Stopwatch();

        internal SensorPublisher(string name)
        {
            channel=name;
            using(var owner=WindowsIdentity.GetCurrent()) permissions=Access(owner.User);
            worker=new Thread(Run) { Name="Dial AI EX · sensori",IsBackground=true };
        }
        internal static PipeSecurity Access(SecurityIdentifier owner)
        {
            var acl=new PipeSecurity();
            acl.SetAccessRuleProtection(true,false);
            acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),
                PipeAccessRights.FullControl,AccessControlType.Deny));
            acl.AddAccessRule(new PipeAccessRule(owner,PipeAccessRights.FullControl,AccessControlType.Allow));
            acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.InteractiveSid,null),
                PipeAccessRights.Read|PipeAccessRights.Synchronize,AccessControlType.Allow));
            return acl;
        }

        internal void Start() { worker.Start(); }

        void Release()
        {
            cached=null;
            if(hardware==null) return;
            try { hardware.Dispose(); } catch(Exception) { }
            hardware=null;
        }
        byte[] Snapshot()
        {
            if(cached!=null && age.ElapsedMilliseconds<900) return cached;
            var frame=new ThermalFrame();
#if EX_TESTS
            frame.Add(Thermal.Cpu,"CPU di prova","CPU Package","Test",48);
            frame.Add(Thermal.Board,"Scheda di prova","System","Test",32);
#else
            if(hardware==null) hardware=new HardwareReader(true,false);
            hardware.Read(frame);
            if(!frame.Has(Thermal.Cpu) || !frame.Has(Thermal.Board)) ThermalZones.Acpi(frame);
#endif
            byte[] data=SensorPacket.Encode(frame);
            cached=new byte[data.Length+4];
            Buffer.BlockCopy(BitConverter.GetBytes(data.Length),0,cached,0,4);
            Buffer.BlockCopy(data,0,cached,4,data.Length);
            age.Restart();
            return cached;
        }

        void Run()
        {
            try
            {
                while(!stopping.WaitOne(0))
                {
                    try
                    {
                        using(var output=new NamedPipeServerStream(channel,PipeDirection.Out,1,
                            PipeTransmissionMode.Byte,PipeOptions.Asynchronous,0,SensorPacket.MaxFrame+4,permissions))
                        {
                            var pending=output.WaitForConnectionAsync();
                            var waits=new WaitHandle[]{stopping,((IAsyncResult)pending).AsyncWaitHandle};
                            int ready=WaitHandle.WaitAny(waits,hardware==null && cached==null ? Timeout.Infinite : 8000);
                            if(ready==WaitHandle.WaitTimeout)
                            {
                                Release();
                                ready=WaitHandle.WaitAny(waits);
                            }
                            if(ready==0) return;
                            pending.GetAwaiter().GetResult();
                            pending.Dispose();
                            byte[] bytes=Snapshot();
                            // The full reply fits into the bounded outbound buffer.
                            if(!output.WriteAsync(bytes,0,bytes.Length).Wait(1500)) continue;
                        }
                    }
                    catch(IOException) { if(stopping.WaitOne(100)) return; }
                    catch(Exception) { Release(); if(stopping.WaitOne(1000)) return; }
                }
            }
            finally { Release(); }
        }
        public void Dispose()
        {
            stopping.Set();
            if(worker.Join(5000)) stopping.Dispose();
        }
    }

#if EX_SERVICE
    internal sealed class TemperatureService : ServiceBase
    {
        SensorPublisher publisher;
        TemperatureService() { ServiceName=SensorPacket.ServiceName; AutoLog=false; }
        static void Main()
        {
            SensorResources.Register();
            using(var service=new TemperatureService()) Run(service);
        }
        protected override void OnStart(string[] args)
        {
            publisher=new SensorPublisher(SensorPacket.PipeName);
            publisher.Start();
        }
        protected override void OnStop() { publisher.Dispose(); }
    }
#endif
}
#endif
