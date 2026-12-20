using System;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace DialEX
{
    // Standard HWiNFO Gadget export. Accept only current values that include a temperature unit.
    internal static class PublishedSensors
    {
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]
        static extern int RegQueryInfoKey(SafeRegistryHandle key,IntPtr cls,IntPtr length,IntPtr reserved,
            IntPtr keys,IntPtr maxKeys,IntPtr maxClass,IntPtr values,IntPtr maxValues,IntPtr maxData,
            IntPtr security,out long written);

        internal static bool Fresh(DateTime written,DateTime now)
        {
            double seconds=(now-written).TotalSeconds;
            return seconds>=0 && seconds<=12;
        }

        internal static void Add(ThermalFrame frame,string label,string formatted,string index)
        {
            if(string.IsNullOrWhiteSpace(label) || label.Length>100 || string.IsNullOrEmpty(formatted) ||
                formatted.Length>40 || label.Any(char.IsControl)) return;
            var input=Regex.Match(formatted,@"^\s*([-+]?\d{1,3}(?:[.,]\d{1,4})?)\s*°\s*([CF])\s*$",RegexOptions.IgnoreCase);
            double c;
            if(!input.Success || !double.TryParse(input.Groups[1].Value.Replace(',','.'),NumberStyles.Float,
                CultureInfo.InvariantCulture,out c)) return;
            if(input.Groups[2].Value.Equals("F",StringComparison.OrdinalIgnoreCase)) c=(c-32)*5/9;
            string name=label.Trim();
            // The flat export has no device tree. Do not infer identity from "Core", "Package" or "Temp #1" alone.
            string part=null;
            if(Regex.IsMatch(name,@"^CPU (Package|Die \(average\)|\(Tctl/Tdie\)|\(Tdie\)|Temperature|Socket|Core #?\d+|Core Max)$|^CPU$|^Core \(Tctl/Tdie\)$",RegexOptions.IgnoreCase)) part=Thermal.Cpu;
            else if(Thermal.Rank(Thermal.Board,name)>0) part=Thermal.Board;
            else if(name.StartsWith("GPU",StringComparison.OrdinalIgnoreCase) && Thermal.Rank(Thermal.Gpu,name)>0) part=Thermal.Gpu;
            if(part!=null) frame.Add(part,"HWiNFO #"+index,name,"HWiNFO Gadget",c);
        }

        internal static void Read(ThermalFrame frame)
        {
            foreach(var root in new[]{Registry.CurrentUser,Registry.LocalMachine})
            {
                try
                {
                    using(var key=root.OpenSubKey(@"SOFTWARE\HWiNFO64\VSB"))
                    {
                        long tick;
                        if(key==null || RegQueryInfoKey(key.Handle,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,
                            IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,out tick)!=0 ||
                            !Fresh(DateTime.FromFileTimeUtc(tick),DateTime.UtcNow)) continue;
                        var values=new ThermalFrame();
                        foreach(string id in key.GetValueNames().Where(n=>Regex.IsMatch(n,@"^Label\d{1,5}$",RegexOptions.IgnoreCase)).Take(512))
                        {
                            string index=id.Substring(5);
                            Add(values,key.GetValue(id) as string,key.GetValue("Value"+index) as string,index);
                        }
                        frame.AddMissing(values);
                    }
                }
                catch(Exception) { /* Optional, independently managed registry view. */ }
            }
        }
    }
}
