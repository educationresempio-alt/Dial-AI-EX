using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DialEX
{
    public sealed class TemperatureStat
    {
        public string Part, Device, Sensor, Source;
        public int Priority, Count;
        public double Min, Mean, Max;
        public double? Current;
        internal TemperatureStat Copy() { return (TemperatureStat)MemberwiseClone(); }
    }

    public sealed class TemperaturePoint
    {
        public string At;
        public double? Cpu, Board, Gpu;
        internal double? Value(int i) { return i==0 ? Cpu : i==1 ? Board : Gpu; }
    }

    public sealed class TemperatureReport
    {
        public int Frames;
        public string At;
        public List<TemperatureStat> Sensors=new List<TemperatureStat>();
        public List<TemperaturePoint> Trend=new List<TemperaturePoint>();
        public List<string> Notes=new List<string>();
        internal TemperatureStat Primary(string part)
        {
            return Sensors.Where(x=>x.Part==part && x.Priority>0 && x.Current.HasValue)
                .OrderBy(x=>x.Priority).ThenByDescending(x=>x.Current).FirstOrDefault();
        }
        internal double? Value(int index)
        {
            var sensor=Primary(Thermal.Parts[index]);
            return sensor==null ? null : sensor.Current;
        }
        internal string Summary()
        {
            return string.Join(" · ",Enumerable.Range(0,3).Select(i=>Thermal.Parts[i]+" "+Thermal.Format(Value(i))));
        }
    }

    internal static class Thermal
    {
        internal const string Cpu="CPU", Board="Scheda madre", Gpu="GPU";
        internal static readonly string[] Parts={Cpu,Board,Gpu};
        internal static string Format(double? value) { return value.HasValue ? value.Value.ToString("0.#")+" °C" : "n.d."; }

        // Zero priority keeps a secondary sensor visible without using it as a component temperature.
        internal static int Rank(string part,string name)
        {
            string s=name.ToLowerInvariant().Trim();
            if (part==Cpu)
            {
                if(s=="cpu package (scheda)") return 5;
                if (Regex.IsMatch(s,@"(package|tctl/tdie|tdie|cpu die|cpu total)")) return 1;
                if (s.Contains("core max") || s.Contains("tctl")) return 2;
                if (Regex.IsMatch(s,@"^(cpu )?(core|p-core|e-core)\s*#?\d+")) return 3;
                if (s=="cpu" || s=="cpu temperature" || s=="core average" || s=="cpu core") return 4;
                if (s=="cpu (socket)" || s=="cpu socket" || s=="cputin" || s=="cpu (peci)" || s=="cpu peci" || s=="cpu (scheda)") return 5;
            }
            if (part==Board && Regex.IsMatch(s,@"^(motherboard|mainboard|system|systin|mb|board|sys|scheda madre|sistema|main board|mother board)( (temperature|temp))?(\s*#?\d+)?$")) return 1;
            if (part==Gpu && Regex.IsMatch(s,@"^(gpu( core| temperature| edge)?|core|edge|gpu temp|gpu diode)$")) return 1;
            return 0;
        }
        internal static string Zone(string label)
        {
            if(string.IsNullOrWhiteSpace(label)) return null;
            string s=Regex.Replace(label.Split('\\','.').Last().Trim().ToUpperInvariant(),@"_\d+$","");
            if(Regex.IsMatch(s,@"^CPU(Z|T|TEMP)?\d*$")) return Cpu;
            if(Regex.IsMatch(s,@"^(GPU|DGPU|IGPU)(Z|T|TEMP)?\d*$")) return Gpu;
            if(Regex.IsMatch(s,@"^(MB|MBRD|MOTHERBOARD|MAINBOARD|BOARD)(Z|T|TEMP)?\d*$")) return Board;
            return null;
        }
    }

    internal sealed class ThermalFrame
    {
        internal readonly string At=DateTimeOffset.Now.ToString("o");
        internal readonly List<TemperatureStat> Sensors=new List<TemperatureStat>();
        internal readonly List<string> Notes=new List<string>();
        internal void Add(string part,string device,string name,string source,double? value)
        {
            if(!value.HasValue || !(value.Value>0 && value.Value<150) || value.Value==127 || string.IsNullOrWhiteSpace(name)) return;
            if(Regex.IsMatch(name,@"distance|tj\s*max|threshold|limit|offset|critical|target",RegexOptions.IgnoreCase)) return;
            if(part==Thermal.Board && Regex.IsMatch(name,@"^(CPU( Socket| Package| PECI| \(PECI\))?|CPUTIN)$",RegexOptions.IgnoreCase))
            {
                part=Thermal.Cpu;
                if(name.Equals("CPU",StringComparison.OrdinalIgnoreCase)) name="CPU (scheda)";
                if(name.Equals("CPU Package",StringComparison.OrdinalIgnoreCase)) name="CPU Package (scheda)";
            }
            if(!Thermal.Parts.Contains(part)) return;
            Sensors.Add(new TemperatureStat {Part=part,Device=device,Sensor=name,Source=source,Current=Math.Round(value.Value,1),
                Priority=Thermal.Rank(part,name)});
        }
        internal bool Has(string part) { return Sensors.Any(t=>t.Part==part && t.Priority>0); }
        internal bool NeedsProcessor { get { return !Sensors.Any(t=>t.Part==Thermal.Cpu && t.Priority>0 && t.Priority<5); } }
        internal void AddMissing(ThermalFrame other)
        {
            foreach(string part in Thermal.Parts)
                if(!Has(part)) Sensors.AddRange(other.Sensors.Where(s=>s.Part==part));
                else if(part==Thermal.Cpu && NeedsProcessor && !other.NeedsProcessor)
                    Sensors.AddRange(other.Sensors.Where(s=>s.Part==part && s.Priority>0 && s.Priority<5));
        }
    }

    internal sealed class ThermalLog
    {
        readonly object gate=new object();
        readonly Dictionary<string,TemperatureStat> totals=new Dictionary<string,TemperatureStat>();
        readonly Queue<TemperaturePoint> trend=new Queue<TemperaturePoint>();
        readonly List<string> notes=new List<string>();
        int frames;
        internal void Push(ThermalFrame frame)
        {
            lock(gate)
            {
                foreach(var channel in totals.Values) channel.Current=null;
                foreach(var reading in frame.Sensors.Where(x=>x.Current.HasValue))
                {
                    string key=string.Join("\n",reading.Part,reading.Device,reading.Sensor,reading.Source);
                    TemperatureStat channel;
                    double v=reading.Current.Value;
                    if(!totals.TryGetValue(key,out channel))
                    {
                        channel=reading.Copy();
                        channel.Min=channel.Max=v;
                        totals[key]=channel;
                    }
                    else if(channel.Current.HasValue) continue;
                    channel.Current=v;
                    channel.Min=Math.Min(channel.Min,v);
                    channel.Max=Math.Max(channel.Max,v);
                    channel.Mean+=(v-channel.Mean)/++channel.Count;
                }
                frames++;
                notes.Clear();
                notes.AddRange(frame.Notes.Distinct());
                var now=new TemperatureReport {Sensors=totals.Values.ToList()};
                trend.Enqueue(new TemperaturePoint {At=frame.At,Cpu=now.Value(0),Board=now.Value(1),Gpu=now.Value(2)});
                while (trend.Count>60) trend.Dequeue();
            }
        }
        internal void Clear() { lock(gate) { totals.Clear(); trend.Clear(); notes.Clear(); frames=0; } }
        internal TemperatureReport Snapshot()
        {
            lock(gate)
            {
                var r=new TemperatureReport { Frames=frames,At=trend.Count==0 ? null : trend.Last().At,Trend=trend.ToList(),Notes=notes.ToList() };
                foreach(var s in totals.Values.OrderBy(x=>Array.IndexOf(Thermal.Parts,x.Part))
                    .ThenBy(x=>x.Priority==0 ? int.MaxValue : x.Priority).ThenBy(x=>x.Device).ThenBy(x=>x.Sensor))
                {
                    var copy=s.Copy(); copy.Mean=Math.Round(s.Mean,1); r.Sensors.Add(copy);
                }
                return r;
            }
        }
    }
}
