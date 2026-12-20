using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using LibreHardwareMonitor.Hardware;

namespace DialEX
{
    internal sealed class HardwareReader : IDisposable
    {
        readonly Computer computer=new Computer();
        readonly List<string> errors=new List<string>();
        internal HardwareReader(bool processor=true,bool graphics=true)
        {
            computer.Open();
            if(processor) Enable(()=>computer.IsCpuEnabled=true,Thermal.Cpu);
            if(graphics) Enable(()=>computer.IsGpuEnabled=true,Thermal.Gpu);
            if(processor) Enable(()=>computer.IsMotherboardEnabled=true,Thermal.Board);
        }
        void Enable(Action enable,string kind)
        {
            try { enable(); }
            catch(Exception) { errors.Add("Lettore integrato non disponibile per "+kind+"."); }
        }
        internal void Read(ThermalFrame frame)
        {
            frame.Notes.AddRange(errors);
            var devices=computer.Hardware.ToList();
            foreach (var hardware in devices)
            {
                string name=hardware.Name;
                if(devices.Count(d=>d.Name==name)>1) name+=" #"+(devices.IndexOf(hardware)+1);
                Visit(hardware,name,frame);
            }
        }
        static void Visit(IHardware h,string device,ThermalFrame frame)
        {
            string part;
            switch(h.HardwareType)
            {
                case HardwareType.Cpu: part=Thermal.Cpu; break;
                case HardwareType.GpuNvidia: case HardwareType.GpuAmd: case HardwareType.GpuIntel: part=Thermal.Gpu; break;
                case HardwareType.Motherboard: case HardwareType.SuperIO: case HardwareType.EmbeddedController: part=Thermal.Board; break;
                default: return;
            }
            try
            {
                h.Update();
                foreach(var s in h.Sensors)
                    if(s.SensorType==SensorType.Temperature && s.Value.HasValue)
                        frame.Add(part,device,s.Name,"LibreHardwareMonitor",s.Value.Value);
            }
            catch(Exception) { frame.Notes.Add("Lettura incompleta per "+part+"."); }
            foreach(var sub in h.SubHardware) Visit(sub,device+" · "+sub.Name,frame);
        }
        public void Dispose() { computer.Close(); }
    }

    internal static class ThermalZones
    {
        // Keep unknown ACPI zones and unlabelled probes out of the three main readings.
        internal static void AddZone(ThermalFrame values,string zone,double tenths,bool processorAndBoardOnly)
        {
            string part=Thermal.Zone(zone);
            if(part==null || (processorAndBoardOnly && part==Thermal.Gpu)) return;
            values.Add(part,zone.Split('\\').Last(),part==Thermal.Board ? "Motherboard" : part,"Windows ACPI",tenths/10d-273.15);
        }
        internal static void Acpi(ThermalFrame frame)
        {
            try
            {
                var values=new ThermalFrame();
                var opt=new EnumerationOptions {ReturnImmediately=true,Rewindable=false,Timeout=TimeSpan.FromSeconds(2)};
                using(var search=new ManagementObjectSearcher(@"root\wmi","SELECT InstanceName,CurrentTemperature FROM MSAcpi_ThermalZoneTemperature WHERE Active=TRUE",opt))
                using(var rows=search.Get())
                    foreach(ManagementObject item in rows) using(item)
                        if(item["CurrentTemperature"]!=null)
                            AddZone(values,Convert.ToString(item["InstanceName"]),Convert.ToDouble(item["CurrentTemperature"],CultureInfo.InvariantCulture),true);
                frame.AddMissing(values);
            }
            catch(ManagementException) { }
            catch(UnauthorizedAccessException) { }
            catch(System.Runtime.InteropServices.COMException) { }
        }
    }
}
