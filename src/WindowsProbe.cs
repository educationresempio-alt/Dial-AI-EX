using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using System.Threading;

namespace DialEX
{
    internal sealed class WindowsProbe
    {
        readonly Report report;
        bool processDetails=true;
        bool memoryOK = true, diskOK = true, queueOK = true;
        readonly HashSet<int> serviceIds=new HashSet<int>();
        long serviceSnapshot;

        public WindowsProbe(Report r) { report = r; }

        internal static long Counter(object value)
        {
            if(value==null || value==DBNull.Value)return -1;
            return Convert.ToInt64(value,CultureInfo.InvariantCulture);
        }
        static long Num(ManagementBaseObject o,string prop)
        {
            long n=Counter(o[prop]);
            if(n<0)throw new InvalidOperationException("Contatore mancante · "+prop);
            return n;
        }

        static void Read(string query, Action<ManagementObject> visit, int timeoutSeconds = 12)
        {
            var options = new EnumerationOptions { ReturnImmediately = true, Rewindable = false, Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
            using (var search = new ManagementObjectSearcher(@"root\cimv2", query, options))
            using (var items = search.Get())
                foreach (ManagementObject item in items)
                    using (item) visit(item);
        }

        bool Optional(string label, Action action)
        {
            try { action(); return true; }
            catch (Exception e)
            {
                if (e is OperationCanceledException) throw;
                report.Warn(label + " · rilevazione non disponibile (" + e.GetType().Name + ").");
                return false;
            }
        }

        void Inventory()
        {
            // Read only the service process IDs. Do not query command lines or arguments.
            serviceSnapshot=DateTime.UtcNow.ToFileTimeUtc();
            Optional("Servizi", delegate
            {
                Read("SELECT ProcessId FROM Win32_Service WHERE State='Running'", o =>
                {
                    int id=(int)Num(o,"ProcessId");
                    if(id>4)serviceIds.Add(id);
                },4);
            });
            Optional("Sistema", delegate
            {
                Read("SELECT Caption, TotalVisibleMemorySize, LastBootUpTime FROM Win32_OperatingSystem", o =>
                {
                    report.Windows = Convert.ToString(o["Caption"]);
                    report.Memory = App.Round(Num(o, "TotalVisibleMemorySize") / 1048576d);
                    var boot = ManagementDateTimeConverter.ToDateTime(Convert.ToString(o["LastBootUpTime"]));
                    report.Days = (int)Math.Max(0, (DateTime.Now - boot).TotalDays);
                });
            });
            Optional("Processore", delegate
            {
                int logical = 0;
                Read("SELECT Name, NumberOfLogicalProcessors FROM Win32_Processor", o =>
                {
                    report.CpuName = Convert.ToString(o["Name"]).Trim();
                    logical += (int)Num(o, "NumberOfLogicalProcessors");
                });
                if (logical > 0) report.Logical = logical;
            });
            Optional("Memoria virtuale", delegate
            {
                bool found = false;
                Read("SELECT AllocatedBaseSize FROM Win32_PageFileUsage", o => { if (Num(o, "AllocatedBaseSize") > 0) found = true; });
                report.Paging = found;
            });
            Optional("Volumi locali", delegate
            {
                Read("SELECT DeviceID, Size, FreeSpace FROM Win32_LogicalDisk WHERE DriveType=3", o =>
                {
                    if (Num(o, "Size") <= 0 || o["FreeSpace"] == null) return;
                    report.Info.Add(o["DeviceID"] + "  " + App.Gb(Num(o,"FreeSpace") / 1073741824d)
                        + " liberi su " + App.Gb(Num(o,"Size") / 1073741824d));
                });
            });
            Optional("Schede video", delegate
            {
                var names = new List<string>();
                Read("SELECT Name FROM Win32_VideoController", o => names.Add(Convert.ToString(o["Name"])));
                report.Gpu = string.Join(", ", names);
            });
        }

        Sample Snapshot(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            try { return ReadCounters(); }
            catch (ManagementException ex)
            {
                if (ex.ErrorCode != ManagementStatus.Timedout) throw;
                report.Warn("Windows ha risposto in ritardo. La lettura dei processi è stata ripetuta.");
                if (token.WaitHandle.WaitOne(400)) token.ThrowIfCancellationRequested();
                return ReadCounters();
            }
        }

        // A saved report supplies only a search term. Rebuild identities and ancestry
        // from one current snapshot, without copying any PID or CPU value from disk.
        internal static Instance[] Running(string name,string lookup,bool agentHistory)
        {
            var sample=new Sample();
            Processes(sample,false);
            using(var me=Process.GetCurrentProcess())
                return MatchRunning(sample,name,lookup,me.Id,ProcessControl.ImagePath,agentHistory);
        }

        internal static Instance[] MatchRunning(Sample sample,string name,string lookup,int self,Func<Proc,string> resolve,bool agentHistory=false)
        {
            var matches=new List<Instance>();
            foreach(var p in sample.Procs.Values)
            {
                if(p.Id<=4 || p.Born<=0 || !string.Equals(p.Name,name,StringComparison.OrdinalIgnoreCase))continue;
                string path=resolve(p);
                if(string.IsNullOrEmpty(path))continue;
                string group=Analyzer.Group(p,sample.Procs,self);
                matches.Add(new Instance(p,group,lookup,agentHistory) {
                    Row=new Work {Name=p.Name,Group=group,ImagePath=path}, Mean=-1, Last=-1 });
            }
            return matches.OrderByDescending(x=>x.Born).ToArray();
        }

        static void Processes(Sample s,bool details)
        {
            string fields="Name,IDProcess,CreatingProcessID,ElapsedTime,Timestamp_Sys100NS,PercentProcessorTime";
            if(details)fields+=",WorkingSetPrivate,IOReadBytesPersec,IOWriteBytesPersec";
            Read("SELECT "+fields+" FROM Win32_PerfRawData_PerfProc_Process",o=>
            {
                string name=Convert.ToString(o["Name"]);
                if(name=="_Total")return;
                int id=(int)Num(o,"IDProcess");
                if(id==0)
                {
                    s.Time=Num(o,"Timestamp_Sys100NS");
                    s.Idle=Num(o,"PercentProcessorTime");
                    return;
                }
                var item=new Proc {Id=id, Parent=(int)Counter(o["CreatingProcessID"]), Born=Counter(o["ElapsedTime"]),
                    Name=Regex.Replace(name,@"#\d+$",""), Ticks=Counter(o["PercentProcessorTime"])};
                if(details)
                {
                    item.RamBytes=Counter(o["WorkingSetPrivate"]);
                    item.ReadBytes=Counter(o["IOReadBytesPersec"]);
                    item.WriteBytes=Counter(o["IOWriteBytesPersec"]);
                }
                s.Procs[id]=item;
            },25);
        }

        Sample ReadCounters()
        {
            var s=new Sample();
            try { Processes(s,processDetails); }
            catch(ManagementException e)
            {
                if(!processDetails || e.ErrorCode==ManagementStatus.Timedout)throw;
                processDetails=false;
                report.Warn("Contatori estesi non disponibili. Misura dei processi limitata alla CPU.");
                s=new Sample();
                Processes(s,processDetails);
            }
            if (s.Time == 0 || s.Procs.Count == 0)
                throw new InvalidOperationException("Windows non ha restituito i contatori CPU necessari per la scansione.");
            if (memoryOK) memoryOK = Optional("Memoria", delegate
            {
                Read("SELECT AvailableMBytes, CommittedBytes, CommitLimit FROM Win32_PerfRawData_PerfOS_Memory", o =>
                {
                    long free=Counter(o["AvailableMBytes"]),limit=Counter(o["CommitLimit"]),committed=Counter(o["CommittedBytes"]);
                    if(free>=0)s.Free=App.Round(free/1024d);
                    if(limit>0 && committed>=0)s.Commit=App.Round(100.0*committed/limit);
                });
            });
            if(s.Free<0 || s.Commit<0)report.Warn("Una o più letture della memoria non sono disponibili.");
            if (queueOK) queueOK = Optional("Coda CPU", delegate
            {
                Read("SELECT ProcessorQueueLength FROM Win32_PerfRawData_PerfOS_System", o => s.Queue = Num(o, "ProcessorQueueLength"));
            });
            if (diskOK) diskOK = Optional("Dischi fisici", delegate
            {
                Read("SELECT Name,PercentIdleTime,PercentIdleTime_Base,AvgDisksecPerTransfer_Base,AvgDisksecPerTransfer,Frequency_PerfTime FROM Win32_PerfRawData_PerfDisk_PhysicalDisk", o =>
                {
                    string name = Convert.ToString(o["Name"]);
                    if (name == "_Total") return;
                    var disk=new DiskSample
                    {
                        Time=Counter(o["PercentIdleTime_Base"]), Idle=Counter(o["PercentIdleTime"]),
                        Ops=Counter(o["AvgDisksecPerTransfer_Base"]), Latency=Counter(o["AvgDisksecPerTransfer"]),
                        Freq=Counter(o["Frequency_PerfTime"])
                    };
                    if(disk.Time<0 || disk.Idle<0)report.Warn("Attività del disco non disponibile per alcune letture.");
                    else s.Disks[name]=disk;
                });
            });
            return s;
        }

        void Extras()
        {
            Optional("Motori GPU", delegate
            {
                var engines = new Dictionary<string, int>();
                Read("SELECT Name, UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine", o =>
                {
                    string unit = Regex.Replace(Convert.ToString(o["Name"]), @"^pid_\d+_", "");
                    if (!engines.ContainsKey(unit)) engines[unit] = 0;
                    engines[unit] += (int)Num(o, "UtilizationPercentage");
                });
                if (engines.Count > 0) report.GpuBusy = App.Bound(engines.Values.Max());
            });
            Optional("Avvio automatico", delegate
            {
                int count = 0;
                Read("SELECT Name FROM Win32_StartupCommand", o => { ++count; });
                report.Info.Add("Voci di avvio registrate da Windows, anche disabilitate · " + count +
                    ". Per controllarne lo stato apri Gestione attività, App di avvio.");
            });
            Optional("Registro eventi", delegate
            {
                const string query = "*[System[TimeCreated[timediff(@SystemTime) <= 2592000000] and " +
                    "((Provider[@Name='Microsoft-Windows-Resource-Exhaustion-Detector'] and EventID=2004) or " +
                    "(Provider[@Name='nvlddmkm'] and EventID=153) or (Provider[@Name='Display'] and EventID=4101) or " +
                    "(Provider[@Name='disk'] and (EventID=7 or EventID=51 or EventID=153)) or " +
                    "(Provider[@Name='Microsoft-Windows-WHEA-Logger'] and (Level=1 or Level=2 or Level=3)))]]";
                var q = new EventLogQuery("System", PathType.LogName, query) { ReverseDirection = true };
                var counts = new Dictionary<string, int>();
                var dates = new Dictionary<string, string>();
                int found = 0;
                using (var reader = new EventLogReader(q))
                {
                    while (found < 200)
                    {
                        using (var ev = reader.ReadEvent())
                        {
                            if (ev == null) break;
                            string key = ev.ProviderName + " · ID " + ev.Id;
                            if (!counts.ContainsKey(key))
                            {
                                counts[key] = 0;
                                dates[key] = ev.TimeCreated.HasValue ? ev.TimeCreated.Value.ToString("dd/MM/yyyy") : "n.d.";
                            }
                            ++counts[key]; ++found;
                        }
                    }
                }
                report.Info.Add("Eventi selezionati negli ultimi 30 giorni · " + found + (found == 200 ? " o più (limite di lettura 200)" : "") +
                    ". I precedenti storici da soli non spiegano il carico attuale.");
                foreach (var kv in counts)
                    report.Info.Add(kv.Key + " · " + kv.Value + " occorrenze · ultimo evento " + dates[kv.Key]);
            });
        }

        public void Run(int seconds, CancellationToken token, Action<int, string> progress, Action<string> step)
        {
            progress(1, "Inventario del PC");
            token.ThrowIfCancellationRequested();
            Inventory();
            step("Controllati sistema, CPU, memoria, volumi locali e schede video.");
            progress(5, "Lettura iniziale dei contatori");
            token.ThrowIfCancellationRequested();
            int own;
            using (var me = Process.GetCurrentProcess()) own = me.Id;
            var analyzer = new Analyzer(report, own, delegate(Proc p)
            {
                // A PID reused after the service snapshot cannot inherit that classification.
                p.Service=p.Born>0 && p.Born<=serviceSnapshot && serviceIds.Contains(p.Id);
                return ProcessControl.ImagePath(p);
            });
            var heat = new ThermalLog();
            using (ThermalFeed.Watch(heat))
            {
                Sample previous = Snapshot(token);
                while (report.Seconds < seconds - 0.1)
                {
                    int ms = (int)Math.Max(250, Math.Min(seconds <= 10 ? 1000 : 2000, (seconds - report.Seconds) * 1000));
                    if (token.WaitHandle.WaitOne(ms)) token.ThrowIfCancellationRequested();
                    Sample current = Snapshot(token);
                    analyzer.Add(previous, current);
                    previous = current;
                    progress(Math.Min(88, 5 + (int)(83 * report.Seconds / seconds)),
                        "Misura in corso  ·  " + Math.Min(seconds, (int)report.Seconds) + " / " + seconds + " s  ·  CPU " +
                        App.Pc(report.Points.Last().Cpu));
                }
            }
            report.Temperatures=heat.Snapshot();
            step("Temperature · " + report.Temperatures.Summary() + " · letture " + report.Temperatures.Frames + ".");
            step("Acquisiti " + report.Points.Count + " intervalli. Ricalcolate le parentele dei processi a ogni lettura.");
            token.ThrowIfCancellationRequested();
            progress(91, "Controllo di GPU, avvio ed eventi");
            Extras();
            token.ThrowIfCancellationRequested();
            step("Verificati GPU, voci di avvio ed eventi selezionati. Le letture mancanti compaiono fra gli avvisi.");
            if (report.Points.Count < 3) report.Warn("Pochi campioni. Per individuare carichi intermittenti usa almeno 30 secondi.");
            analyzer.Finish();
            if(report.Disk<0)report.Warn("Nessuna coppia di letture valida per l’attività dei dischi.");
            if(processDetails)step("Calcolati picchi di RAM privata e medie I/O sui dati disponibili per processo. L’I/O comprende file, rete e dispositivi.");
            progress(93,"Verifica locale delle firme dei processi…");
            ProcessCategory.Classify(report.Processes,SignatureReader.Read,token);
            step(ProcessCategory.Summary(report.Processes));
            progress(97, "Salvataggio del rapporto locale");
        }
    }
}
