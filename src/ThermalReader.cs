using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using System.Threading;

namespace DialEX
{
    internal sealed class SensorReader : IDisposable
    {
        HardwareReader hardware;
        readonly DriverState driver;
        readonly bool admin;
        internal readonly bool Connected;
        internal readonly int ServiceId;
        readonly HashSet<string> disabled=new HashSet<string>();
        int round;
        internal SensorReader()
        {
            Connected=SensorSession.Active;
            admin=SensorSetup.Admin();
            driver=SensorSetup.State();
            ServiceId=Connected ? 0 : AutomaticSensors.RunningPid();
            try { hardware=new HardwareReader(!Connected && ServiceId==0,true); } catch(Exception) { hardware=null; }
        }

        static void ReadWindows(ManagementObject o,ThermalFrame values)
        {
            if(o["HighPrecisionTemperature"]!=null)
                ThermalZones.AddZone(values,Convert.ToString(o["Name"]),Convert.ToDouble(o["HighPrecisionTemperature"],CultureInfo.InvariantCulture),false);
        }
        internal static void External(ThermalFrame values,string id,string name,string source,double value)
        {
            string[] p=id.Trim('/').Split('/');
            if(p.Length<3) return;
            string hw=p[0].ToLowerInvariant();
            string part=null;
            if(Regex.IsMatch(hw,@"^(intelcpu|amdcpu|amdcpu[0-9a-f]+|cpu)$")) part=Thermal.Cpu;
            else if(hw.Contains("gpu")) part=Thermal.Gpu;
            else if(Regex.IsMatch(hw,@"^(lpc|mainboard|motherboard|superio|embeddedcontroller|nct\w+|it\d+\w*|w83\w+|ec)$")) part=Thermal.Board;
            if(part==null) return;
            string number=Regex.IsMatch(p[1],@"^\d+$") ? " #"+p[1] : "";
            values.Add(part,hw+number,name,source,value);
        }
        void Fallback(string scope,string query,ThermalFrame frame,Action<ManagementObject,ThermalFrame> add)
        {
            if(disabled.Contains(scope) || (Thermal.Parts.All(frame.Has) && !frame.NeedsProcessor)) return;
            try
            {
                var values=new ThermalFrame();
                var opt=new EnumerationOptions {ReturnImmediately=true,Rewindable=false,Timeout=TimeSpan.FromSeconds(2)};
                using(var search=new ManagementObjectSearcher(scope,query,opt))
                using(var results=search.Get())
                    foreach(ManagementObject o in results) using(o) add(o,values);
                frame.AddMissing(values);
                if(values.Sensors.Count==0) disabled.Add(scope);
            }
            catch(Exception) { disabled.Add(scope); }
        }
        internal ThermalFrame Read()
        {
            var frame=new ThermalFrame();
            if(++round%30==0) disabled.Clear();
            if(hardware==null) frame.Notes.Add("Lettore integrato non disponibile. Verifica delle fonti Windows.");
            else
            {
                try { hardware.Read(frame); }
                catch(Exception) { frame.Notes.Add("Lettura hardware incompleta."); }
            }
            if(Connected) SensorSession.Sample(frame);
            bool automatic=ServiceId>0 && AutomaticSensors.Sample(frame,ServiceId);
            foreach(string service in new[]{"LibreHardwareMonitor","OpenHardwareMonitor"})
                Fallback(@"root\"+service,"SELECT Identifier, Name, Value FROM Sensor WHERE SensorType='Temperature'",frame,
                    (item,list)=>{
                        if(item["Value"]!=null)
                            External(list,Convert.ToString(item["Identifier"]),Convert.ToString(item["Name"]),
                                "WMI "+service,Convert.ToDouble(item["Value"],CultureInfo.InvariantCulture));
                    });
            if(frame.NeedsProcessor || !frame.Has(Thermal.Board) || !frame.Has(Thermal.Gpu)) PublishedSensors.Read(frame);
            Fallback(@"root\cimv2","SELECT Name, HighPrecisionTemperature FROM Win32_PerfFormattedData_Counters_ThermalZoneInformation",frame,ReadWindows);
            if(admin && !Connected && (!frame.Has(Thermal.Cpu) || !frame.Has(Thermal.Board))) ThermalZones.Acpi(frame);
            if(frame.NeedsProcessor || !frame.Has(Thermal.Board))
                frame.Notes.Add(SensorSetup.Hint(driver,admin || Connected || automatic));
            return frame;
        }
        public void Dispose() { if(hardware!=null) hardware.Dispose(); }
    }

    // One background reader for the live page and any concurrent diagnostic scan.
    internal static class ThermalFeed
    {
        static readonly object gate=new object();
        static readonly List<Lease> listeners=new List<Lease>();
        static bool shuttingDown;
        static readonly AutoResetEvent changed=new AutoResetEvent(false);
        static Thread worker;
        static int revision;
        internal static void Refresh()
        {
            Interlocked.Increment(ref revision);
            changed.Set();
        }
        internal static IDisposable Watch(ThermalLog log)
        {
            lock(gate)
            {
                if(shuttingDown) throw new ObjectDisposedException("ThermalFeed");
                var lease=new Lease(log);
                listeners.Add(lease);
                if(worker==null)
                {
                    worker=new Thread(Poll){ IsBackground=true,Name="Temperature Dial AI EX" };
                    worker.Start();
                }
                else changed.Set();
                return lease;
            }
        }
        sealed class Lease : IDisposable
        {
            internal readonly ThermalLog Log;
            internal Lease(ThermalLog l) { Log=l; }
            public void Dispose()
            {
                lock(gate)
                {
                    if(listeners.Remove(this) && listeners.Count==0) changed.Set();
                }
            }
        }
        static void Poll()
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("it-IT");
            SensorReader reader=null;
            int seen=-1;
            try
            {
                while(true)
                {
                    Lease[] pending;
                    lock(gate)
                    {
                        if(shuttingDown) break;
                        pending=listeners.ToArray();
                    }
                    if(pending.Length==0)
                    {
                        // Pause all reads immediately. Avoid closing and reopening hardware
                        // when the user briefly pauses, clears the chart and resumes.
                        if(changed.WaitOne(4000)) continue;
                        lock(gate) if(listeners.Count==0) break;
                        continue;
                    }
                    ThermalFrame frame;
                    try
                    {
                        int now=Volatile.Read(ref revision);
                        if(reader!=null && (seen!=now || reader.Connected!=SensorSession.Active ||
                            (!reader.Connected && reader.ServiceId!=AutomaticSensors.RunningPid())))
                        {
                            try { reader.Dispose(); } catch(Exception) { }
                            reader=null;
                        }
                        if(reader==null) { reader=new SensorReader(); seen=now; }
                        frame=reader.Read();
                    }
                    catch(Exception)
                    {
                        frame=new ThermalFrame();
                        frame.Notes.Add("Sensori non raggiungibili. Nuovo tentativo in corso.");
                    }
                    // A new subscription must never receive a frame from before the pause.
                    lock(gate)
                    {
                        if(seen==Volatile.Read(ref revision) || reader==null)
                            foreach(var sink in pending) if(listeners.Contains(sink)) sink.Log.Push(frame);
                    }
                    changed.WaitOne(2000);
                }
            }
            finally
            {
                try { if(reader!=null) reader.Dispose(); } catch(Exception) { }
                lock(gate)
                {
                    worker=null;
                    if(listeners.Count>0)
                    {
                        worker=new Thread(Poll){ IsBackground=true,Name="Temperature Dial AI EX" };
                        worker.Start();
                    }
                }
            }
        }
        internal static void Shutdown()
        {
            Thread exiting;
            lock(gate) { shuttingDown=true; listeners.Clear(); exiting=worker; changed.Set(); }
            SensorSession.Close();
            if(exiting!=null) exiting.Join(2000);
        }
    }
}
