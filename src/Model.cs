using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DialEX
{
    internal static class App
    {
        public const string Name = "Dial AI EX";
        public const string Version = "2.5.0";
        public const string Other = "Fuori dagli agenti";
        public const string Agents = "ChatGPT / Codex";
        public const string Child = "Avviati dagli agenti";
        public const string Self = Name;
        public static string Now() { return DateTimeOffset.Now.ToString("o"); }
        public static string Local(string iso)
        {
            DateTimeOffset d;
            return DateTimeOffset.TryParse(iso, out d) ? d.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss") : "Data assente";
        }
        public static string Pc(double n) { return n < 0 ? "n.d." : n.ToString("0.#") + "%"; }
        public static string Gb(double n) { return n < 0 ? "n.d." : n.ToString("0.#") + " GiB"; }
        public static string Ram(double mib)
        {
            if(mib<0)return "n.d.";
            if(mib>=1024)return (mib/1024).ToString("0.##")+" GiB";
            if(mib>0 && mib<0.1)return "<0,1 MiB";
            return mib.ToString("0.#")+" MiB";
        }
        public static string Rate(double mib)
        {
            if(mib<0)return "n.d.";
            if(mib>=1024)return (mib/1024).ToString("0.##")+" GiB/s";
            if(mib>=1 || mib==0)return mib.ToString("0.##")+" MiB/s";
            return mib<1.0/1024?"<1 KiB/s":(mib*1024).ToString("0")+" KiB/s";
        }
        public static double Bound(double value) { return Math.Min(100, Math.Max(0, value)); }
        public static double Round(double value) { return Math.Round(value, 2); }
    }

    public sealed class LogEntry
    {
        public string When, Kind, Text, Scan, Origin;
    }

    public sealed class Work
    {
        public string Name, Group, Category, Publisher, Signature, Location, Reason;
        public double Mean, Peak;
        public double PeakRamMiB=-1, ReadMiBs=-1, WriteMiBs=-1;
        internal double IoMiBs {get {return ReadMiBs<0 || WriteMiBs<0 ? -1 : ReadMiBs+WriteMiBs;}}
        internal double ReadTotal, WriteTotal;
        internal bool HasIntervals;
        public int MaxCount;
        // Never serialize local paths or operational identities. Only the coarse area is saved.
        internal string ImagePath, VerifiedPath, FileId;
        internal bool IsKernel, IsSelf, IsService, InFinalSample;
        internal string PackageName;
        internal readonly List<Instance> Live = new List<Instance>();
    }

    internal sealed class Instance
    {
        internal readonly int Id;
        internal readonly long Born;
        internal readonly string Name, Group, Scan;
        internal readonly bool FromAgent;
        internal Work Row;
        internal string ImagePath { get { return Row == null ? null : Row.ImagePath; } }
        internal double Mean, Last;
        internal bool Ended;

        internal Instance(Proc p, string group, string scan, bool fromAgent)
        {
            Id = p.Id; Born = p.Born; Name = p.Name; Group = group; Scan = scan;
            FromAgent = fromAgent || group == App.Agents || group == App.Child;
        }
        internal string Identity { get { return Name + " · PID " + Id + " · avvio " + DateTime.FromFileTime(Born).ToString("dd/MM HH:mm:ss"); } }
    }

    public sealed class Drive
    {
        public string Name;
        public double Busy, MaxBusy, LatencyMs;
        public long Operations;
    }

    public sealed class Measurement
    {
        public double Seconds, Cpu, Other = -1, FreeGiB = -1, Commit = -1, Disk = -1, Queue = -1;
    }

    public sealed class Report
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Version = App.Version, Started = App.Now(), Ended;
        public string CpuName = "Processore", Windows = "Windows", Gpu = "";
        public int Logical = Environment.ProcessorCount;
        public int Days = -1;
        public double Memory = -1, GpuBusy = -1, InitialFree = -1;
        public bool? Paging;
        public double Seconds, Cpu, Peak, Other, Direct, Child, Diagnostic, Unknown;
        public double Free = -1, Commit = -1, Disk = -1, Queue = -1;
        public List<Work> Processes = new List<Work>();
        public List<Drive> Drives = new List<Drive>();
        public List<Measurement> Points = new List<Measurement>();
        public List<string> Info = new List<string>(), Warnings = new List<string>();
        public List<string> Actions = new List<string>(), Steps = new List<string>();
        public string Finding;
        public TemperatureReport Temperatures;
        public void Warn(string message) { if (!Warnings.Contains(message)) Warnings.Add(message); }
        public string Summary()
        {
            return "CPU " + App.Pc(Cpu) + " · CPU senza agenti " + App.Pc(Other) +
                " · RAM disponibile " + App.Gb(Free) + " · disco " + App.Pc(Disk);
        }
        public string Compare(Report previous)
        {
            if (previous == null) return "Per il confronto occorre una seconda scansione.";
            if (previous.Logical != Logical || previous.CpuName != CpuName)
                return "Processore o capacità diversi. Le misure non sono direttamente confrontabili.";
            return "Rispetto al " + App.Local(previous.Started) + "  ·  CPU " + Change(Cpu, previous.Cpu)
                + "  ·  CPU senza agenti " + Change(Other, previous.Other)
                + "  ·  disco " + Change(Disk, previous.Disk) + "  (punti percentuali)";
        }
        static string Change(double now, double before)
        {
            if (now < 0 || before < 0) return "n.d.";
            return (now - before).ToString("+0.#;-0.#;0");
        }
        public void Interpret()
        {
            Actions.Clear();
            var top = Processes.FirstOrDefault(x => x.Group != App.Self);
            bool memory = (Memory > 0 && Free >= 0 && Free / Memory < 0.1) || Commit >= 90;
            bool high = Cpu >= 85;
            var main = new List<string>();
            if (high)
            {
                main.Add("CPU molto occupata");
                if (top != null && top.Mean >= 10)
                    Actions.Add(top.Name + " ha usato il " + App.Pc(top.Mean) + " della CPU. " +
                        (top.MaxCount > 1 ?
                        "Ripeti la misura con un solo lavoro alla volta." :
                        "Verifica quale attività sta eseguendo e ripeti la prova quando termina."));
                else Actions.Add("Ripeti la misura per 60 secondi. Molti lavori brevi possono terminare tra due campioni.");
            }
            if (memory)
            {
                main.Add("poco margine di memoria");
                var largest=Processes.Where(p=>p.Group!=App.Self && p.PeakRamMiB>0).OrderByDescending(p=>p.PeakRamMiB).FirstOrDefault();
                Actions.Add(largest==null ? "Salva il lavoro e confronta la memoria con meno applicazioni aperte. Verifica il limite di memoria impegnata." :
                    "Picco di RAM privata più alto per "+largest.Name+" ("+App.Ram(largest.PeakRamMiB)+"). Confronta una prova con meno applicazioni aperte.");
            }
            if (Disk >= 85)
            {
                main.Add("disco molto attivo");
                var activeDisk=Drives.OrderByDescending(d=>d.Busy).FirstOrDefault();
                string latency=activeDisk!=null && activeDisk.LatencyMs>=0 ?
                    "Disco "+activeDisk.Name+" · latenza media "+activeDisk.LatencyMs.ToString("0.##")+" ms. ":"";
                var busiest=Processes.Where(p=>p.Group!=App.Self && p.IoMiBs>0).OrderByDescending(p=>p.IoMiBs).FirstOrDefault();
                Actions.Add(latency+(busiest==null?"Controlla copie, download e sincronizzazioni in corso.":
                    "I/O più alto per "+busiest.Name+" ("+App.Rate(busiest.IoMiBs)+"), inclusi rete e dispositivi."));
            }
            if (main.Count == 0)
            {
                main.Add(Peak >= 95 ? "Picco di CPU durante la prova" : "Nessuna saturazione media evidente");
                Actions.Add("Ripeti la scansione mentre avverti il rallentamento e confronta prove di durata e carico simili.");
            }
            Finding = string.Join(" · ", main);
            Finding = char.ToUpper(Finding[0]) + Finding.Substring(1);
            if (Paging == false) Actions.Add("File di paging non rilevato. Verifica la configurazione se la memoria impegnata si avvicina al limite.");
            if (Unknown >= 10) Warn("Una quota della CPU non è stata attribuita. Alcuni processi possono essersi chiusi tra due letture.");
            if (Diagnostic >= 5) Warn("La scansione ha inciso sul carico. Ripeti la misura con una durata maggiore.");
        }
    }

    internal sealed class Proc
    {
        public int Id, Parent;
        public string Name;
        public long Born, Ticks;
        internal long RamBytes=-1, ReadBytes=-1, WriteBytes=-1;
        internal string PackageName;
        internal bool Service;
    }
    internal sealed class DiskSample
    {
        public long Time, Idle, Ops=-1, Latency=-1, Freq=-1;
    }
    internal sealed class Sample
    {
        public long Time, Idle;
        public double Free = -1, Commit = -1, Queue = -1;
        public Dictionary<int, Proc> Procs = new Dictionary<int, Proc>();
        public Dictionary<string, DiskSample> Disks = new Dictionary<string, DiskSample>();
    }

    internal sealed class Analyzer
    {
        readonly int self;
        readonly Func<Proc,string> resolveImage;
        static readonly string ApplicationPath=typeof(Analyzer).Assembly.Location;
        readonly Report r;
        readonly Dictionary<string, Work> tasks = new Dictionary<string, Work>(StringComparer.Ordinal);
        Dictionary<int, Instance> last = new Dictionary<int, Instance>();
        readonly Dictionary<string, Drive> drives = new Dictionary<string, Drive>();
        readonly Dictionary<string, double> diskTimes = new Dictionary<string, double>();
        double weightedCpu, queueTime, queueSum;
        public Analyzer(Report report, int selfId, Func<Proc,string> resolver=null)
        {
            r = report; self = selfId; resolveImage=resolver;
        }

        public static string Group(Proc item, Dictionary<int, Proc> processes, int selfId)
        {
            Proc p = item;
            for (int i = 0; i < 32; ++i)
            {
                if (p.Id == selfId) return App.Self;
                if (p.Name.Equals("ChatGPT", StringComparison.OrdinalIgnoreCase)
                    || p.Name.Equals("codex", StringComparison.OrdinalIgnoreCase)
                    || p.Name.StartsWith("codex-", StringComparison.OrdinalIgnoreCase))
                    return i == 0 ? App.Agents : App.Child;
                Proc parent;
                if (p.Parent <= 0 || p.Id == p.Parent || !processes.TryGetValue(p.Parent, out parent)
                    || parent.Born > p.Born) break;
                p = parent;
            }
            return App.Other;
        }

        const double MiB=1048576d;
        sealed class Totals
        {
            internal double Cpu, Ram;
            internal bool MissingRam;
            internal int Count;
        }
        // An instance can disappear between samples or be replaced at the same PID.
        // Never charge the new process for its predecessor's counters.
        static double Delta(long previous,long next,bool matched,bool born)
        {
            if(next<0)return -1;
            if(matched)return previous>=0 && next>=previous ? next-previous : -1;
            return born?next:-1;
        }
        static void Accumulate(ref double total,double value)
        {
            // A missing interval is not zero throughput.
            if(total<0 || value<0)total=-1;
            else total+=value;
        }
        double Observe(Sample previous,Sample sample,double seconds)
        {
            var active=new Dictionary<Work,Totals>();
            var live=new Dictionary<int,Instance>();
            foreach(Proc p in sample.Procs.Values)
            {
                if(p.Id<=0)continue;
                Instance instance;
                bool same=last.TryGetValue(p.Id,out instance) && p.Born>0 && instance.Born==p.Born && instance.Name==p.Name;
                string image=same ? instance.Row.ImagePath : resolveImage==null ? null : resolveImage(p);
                bool own=p.Id==self || SensorSession.IsReader(p.Id) || AutomaticSensors.IsReader(p)
                    || (image!=null && string.Equals(image,ApplicationPath,StringComparison.OrdinalIgnoreCase));
                string group=own ? App.Self : Group(p,sample.Procs,self);
                string package=same?instance.Row.PackageName:p.PackageName;
                bool service=same?instance.Row.IsService:p.Service;
                bool kernel=p.Id==4 && string.Equals(p.Name,"System",StringComparison.OrdinalIgnoreCase);
                string key=group+"|"+p.Name+"|"+(kernel?"K":own?"D":"P")+"|"+image+"|"+package+"|"+service;
                Work row;
                if(!tasks.TryGetValue(key,out row))
                {
                    row=new Work {Name=p.Name,Group=group,ImagePath=image,IsKernel=kernel,IsSelf=own,PackageName=package,IsService=service};
                    tasks.Add(key,row);
                }
                if(!same || instance.Group!=group)
                    instance=new Instance(p,group,r.Id,same && instance.FromAgent){Row=row};
                live[p.Id]=instance;
                Totals values;
                if(!active.TryGetValue(row,out values))active.Add(row,values=new Totals());
                values.Count++;
                if(p.RamBytes>=0)values.Ram+=p.RamBytes;
                else values.MissingRam=true;
                if(previous==null)continue;

                Proc old;
                bool matched=previous.Procs.TryGetValue(p.Id,out old) && p.Born>0 && p.Born==old.Born && p.Name==old.Name;
                bool born=p.Born>=previous.Time && p.Born<=sample.Time;
                double ticks=Delta(matched?old.Ticks:-1,p.Ticks,matched,born);
                double share=App.Bound(100.0*ticks/((sample.Time-previous.Time)*(double)r.Logical));
                values.Cpu+=share;
                instance.Mean+=share*seconds;
                instance.Last=App.Round(share);
                row.HasIntervals=true;
                Accumulate(ref row.ReadTotal,Delta(matched?old.ReadBytes:-1,p.ReadBytes,matched,born));
                Accumulate(ref row.WriteTotal,Delta(matched?old.WriteBytes:-1,p.WriteBytes,matched,born));
            }
            last=live;
            double outside=0;
            foreach(var pair in active)
            {
                var w=pair.Key;
                var values=pair.Value;
                // Peak of simultaneous totals, not the sum of each instance's peak.
                if(!values.MissingRam)w.PeakRamMiB=Math.Max(w.PeakRamMiB,values.Ram/MiB);
                double value=App.Bound(values.Cpu);
                if(w.Group==App.Other)outside+=value;
                w.Mean+=value*seconds;
                w.Peak=Math.Max(w.Peak,value);
                w.MaxCount=Math.Max(w.MaxCount,values.Count);
            }
            if(sample.Free>=0 && (r.Free<0 || sample.Free<r.Free))r.Free=sample.Free;
            if(sample.Commit>=0)r.Commit=Math.Max(r.Commit,sample.Commit);
            return App.Round(App.Bound(outside));
        }

        public void Add(Sample a, Sample b)
        {
            long delta = b.Time - a.Time;
            if (delta <= 0 || a.Idle<0 || b.Idle < a.Idle || r.Logical<=0)
                throw new InvalidOperationException("Contatori CPU non coerenti. Ripeti la scansione.");
            double seconds = delta / 1e7;
            double capacity = (double)delta * r.Logical;
            double cpu = App.Bound(100.0 - 100.0 * (b.Idle - a.Idle) / capacity);
            if(r.Seconds==0) {r.InitialFree=a.Free;Observe(null,a,0);}
            r.Seconds += seconds;
            weightedCpu += cpu * seconds;
            r.Peak = Math.Max(cpu, r.Peak);
            double outside=Observe(a,b,seconds);
            var pt = new Measurement { Seconds = App.Round(r.Seconds), Cpu = App.Round(cpu), Other=outside, FreeGiB = b.Free,
                Commit = b.Commit, Queue = b.Queue };
            if (b.Queue >= 0) { queueTime += seconds; queueSum += b.Queue * seconds; }
            foreach (var pair in b.Disks)
            {
                string key = pair.Key;
                DiskSample prev, next = pair.Value;
                if (!a.Disks.TryGetValue(key, out prev) || prev.Time<0 || prev.Idle<0 || next.Time <= prev.Time || next.Idle < prev.Idle) continue;
                double dt = (next.Time - prev.Time) / 1e7;
                double busy = App.Bound(100.0 - (next.Idle - prev.Idle) / 1e5 / dt);
                if (!drives.ContainsKey(key)) { drives[key] = new Drive { Name = key }; diskTimes[key] = 0; }
                Drive drive = drives[key];
                drive.Busy += busy * dt;
                diskTimes[key] += dt;
                drive.MaxBusy = Math.Max(drive.MaxBusy, busy);
                pt.Disk = Math.Max(pt.Disk, App.Round(busy));
                if (prev.Ops>=0 && prev.Latency>=0 && next.Ops > prev.Ops && next.Latency >= prev.Latency && next.Freq > 0 && prev.Freq==next.Freq)
                {
                    drive.Operations += next.Ops - prev.Ops;
                    drive.LatencyMs += 1000.0 * (next.Latency - prev.Latency) / next.Freq;
                }
            }
            r.Points.Add(pt);
        }

        public void Finish()
        {
            if (r.Seconds <= 0) throw new InvalidOperationException("Non ci sono intervalli validi.");
            r.Cpu = App.Round(weightedCpu / r.Seconds);
            r.Peak = App.Round(r.Peak);
            r.Queue = queueTime > 0 ? App.Round(queueSum / queueTime) : -1;
            foreach (var item in last.Values)
            {
                item.Row.InFinalSample=true;
                if (item.Born <= 0) continue;
                item.Mean = App.Round(item.Mean / r.Seconds);
                item.Row.Live.Add(item);
            }
            foreach (var task in tasks.Values)
            {
                if(task.HasIntervals)
                {
                    if(task.ReadTotal>=0)task.ReadMiBs=task.ReadTotal/MiB/r.Seconds;
                    if(task.WriteTotal>=0)task.WriteMiBs=task.WriteTotal/MiB/r.Seconds;
                }
                task.Mean /= r.Seconds;
                if (task.Group == App.Other) r.Other += task.Mean;
                if (task.Group == App.Agents) r.Direct += task.Mean;
                if (task.Group == App.Child) r.Child += task.Mean;
                if (task.Group == App.Self) r.Diagnostic += task.Mean;
                task.Mean = App.Round(task.Mean);
                task.Peak = App.Round(task.Peak);
            }
            r.Unknown = App.Round(Math.Max(0, r.Cpu - r.Other - r.Direct - r.Child - r.Diagnostic));
            r.Other = App.Round(r.Other); r.Direct = App.Round(r.Direct);
            r.Child = App.Round(r.Child); r.Diagnostic = App.Round(r.Diagnostic);
            r.Processes = tasks.Values.Where(w => w.Mean > 0 || w.InFinalSample || w.PeakRamMiB>0 || w.ReadMiBs>0 || w.WriteMiBs>0).OrderByDescending(w => w.Mean).ThenBy(w => w.Name).ToList();
            foreach (var disk in drives.Values)
            {
                disk.Busy = App.Round(disk.Busy / diskTimes[disk.Name]);
                disk.MaxBusy = App.Round(disk.MaxBusy);
                disk.LatencyMs = disk.Operations == 0 ? -1 : App.Round(disk.LatencyMs / disk.Operations);
                r.Disk = Math.Max(r.Disk, disk.Busy);
                r.Drives.Add(disk);
            }
            r.Drives.Sort((a, b) => b.Busy.CompareTo(a.Busy));
            r.Seconds = App.Round(r.Seconds);
            r.Ended = App.Now();
            r.Interpret();
        }
    }
}
