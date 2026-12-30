using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace DialEX
{
    internal static class Tests
    {
        static int count;
        static void Check(bool test, string description)
        {
            if (!test) throw new Exception("Test fallito · " + description);
            Console.WriteLine("OK  " + description);
            count++;
        }
        static void Put(Sample s,int id,int parent,string name,long born,long ticks)
        {
            s.Procs[id] = new Proc { Id=id, Parent=parent, Name=name, Born=born, Ticks=ticks };
        }
        static Report Fixture()
        {
            var a = new Sample { Time=100000000, Idle=0 };
            var b = new Sample { Time=110000000, Idle=1000000, Free=12, Commit=65, Queue=8 };
            Put(a,1,0,"codex",1,500);
            Put(a,4,0,"app",3,30000000);
            Put(b,1,0,"codex",1,2000500);
            Put(b,2,1,"pwsh",100000001,1000000);
            Put(b,3,2,"blender",100000002,22000000);
            Put(b,8,2,"blender",100000003,6000000);
            Put(b,4,0,"MsMpEng",100000004,4000000);
            Put(b,5,0,"blender",100000005,1000000);
            Put(b,6,0,"Dial-AI-EX",100000006,1000000);
            Put(b,7,0,"Battle.net",100000007,2000000);
            a.Disks["0 C:"] = new DiskSample {Time=100000000, Idle=0, Ops=0, Latency=0, Freq=10000000};
            b.Disks["0 C:"] = new DiskSample {Time=110000000, Idle=9000000, Ops=100, Latency=1000000, Freq=10000000};
            var r = new Report { Logical=4,Memory=32, Started="2026-01-02T10:00:00+01:00", CpuName="CPU di prova" };
            var analyzer = new Analyzer(r,6);
            analyzer.Add(a,b); analyzer.Finish();
            Check(r.Cpu==97.5 && r.Direct==5 && r.Child==72.5 && r.Diagnostic==2.5,"CPU e processi discendenti nati durante la scansione");
            Check(r.Other==17.5 && r.Unknown==0,"CPU senza agenti e capacità complessiva");
            Check(r.Processes.Count(t=>t.Name=="blender")==2 && r.Processes[0].MaxCount==2,"Stesso nome con origini diverse e più istanze");
            Check(r.Processes.Single(t=>t.Name=="MsMpEng").Mean==10,"Riuso di un identificativo processo");
            Check(r.Disk==10 && r.Drives.Single().LatencyMs==1,"Attività e latenza disco");
            Check(r.Finding.Contains("CPU") && r.Actions[0].Contains("blender"),"Indicazione sulla concorrenza");
            b.Procs[1].Born=b.Time;
            Check(Analyzer.Group(b.Procs[3],b.Procs,6)==App.Other,"Esclusione di un genitore più recente del processo figlio");
            return r;
        }

        static Work Classify(string name,string path,string verdict,string publisher="",bool microsoft=false)
        {
            var work=new Work {Name=name,Group=App.Other,ImagePath=path};
            ProcessCategory.ClassifyOne(work,new SignatureResult {Status=verdict,FinalPath=path,Publisher=publisher,MicrosoftRoot=microsoft});
            return work;
        }
        static void VerifyCategories()
        {
            string win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string os=Path.Combine(win,@"System32\svchost.exe");
            const string vendor="Microsoft Windows";
            const string outside=@"Q:\Example\svchost.exe";
            Check(Classify("svchost",os,"Valid",vendor,true).Category==ProcessCategory.Windows,"Cartella di Windows e catena Microsoft verificate");
            Check(Classify("svchost",win+@"-copy\svchost.exe","Valid",vendor,true).Category==ProcessCategory.Review,"Prefisso di cartella simile escluso");
            Check(Classify("svchost",outside,"Valid",vendor,true).Category==ProcessCategory.Review,"Nome di sistema in posizione anomala");
            Check(Classify("svchost",os,"Valid",vendor,false).Category==ProcessCategory.Review,"La sola denominazione dell’editore non basta per Windows");
            Check(Classify("svchost",null,"Unknown").Category==ProcessCategory.Unavailable,"Un nome senza percorso non identifica Windows");
            Check(Classify("suite",outside,"Valid",vendor,true).Category==ProcessCategory.Microsoft,"Programma Microsoft fuori dalla cartella Windows");
            Check(Classify("editor",outside,"Valid","Example").Category==ProcessCategory.Signed,"Firma di un editore terzo");
            Check(Classify("editor",outside,"Unsigned").Category==ProcessCategory.Review &&
                Classify("editor",outside,"Invalid").Category==ProcessCategory.Review,"Firma assente e integrità non confermata");
            Check(Classify("editor",outside,"Unknown","Example").Category==ProcessCategory.Unavailable &&
                Classify("editor",outside,"Unknown","Example").Publisher=="","Editore non attribuito con firma incerta");
            Check(Classify("setup",@"Q:\Temp\setup.exe","Valid","Example").Category==ProcessCategory.Review,"Posizione temporanea anche per un file firmato");
            var pack=new Work {Name="host",PackageName="Pacchetto.Demo"};
            ProcessCategory.ClassifyOne(pack,new SignatureResult {Status="Unsigned",FinalPath=@"Q:\Apps\host.exe"});
            Check(pack.Category==ProcessCategory.Packaged && string.IsNullOrEmpty(pack.Publisher),"Identità del pacchetto distinta dalla firma individuale");
            ProcessCategory.ClassifyOne(pack,new SignatureResult {Status="Invalid",FinalPath=@"Q:\Apps\host.exe"});
            Check(pack.Category==ProcessCategory.Review,"Un pacchetto non nasconde gli errori di integrità");
            var service=new Work {Name="service",IsService=true};
            ProcessCategory.ClassifyOne(service,null);
            Check(service.Category==ProcessCategory.Service && string.IsNullOrEmpty(service.Publisher),"Servizi registrati separati dai file verificati");
            var legacy=new Work {Name="demo",Group="Altri processi"};
            ProcessCategory.NormalizeHistory(legacy);
            Check(legacy.Group==App.Other && legacy.Category==ProcessCategory.Legacy,"Cronologia senza firme distinta dalle verifiche correnti");
            var a=new Sample {Time=100000000};
            var b=new Sample {Time=110000000};
            Put(b,11,0,"host",100000001,4000000);
            Put(b,12,0,"host",100000002,3000000);
            Put(b,13,0,"idleApp",100000003,0);
            Put(b,14,0,"codex",100000004,1000000);
            Put(b,15,14,"host",100000005,1000000);
            var report=new Report {Logical=1};
            var engine=new Analyzer(report,99,p=>p.Id==12?@"Q:\Example\B\host.exe":@"Q:\Example\A\"+p.Name+".exe");
            engine.Add(a,b);engine.Finish();
            int reads=0;
            ProcessCategory.Classify(report.Processes,delegate(string file)
            {
                ++reads;
                return new SignatureResult {Status=file.Contains(@"\B\")?"Unsigned":"Valid",Publisher="Firma <test>",FinalPath=file};
            },CancellationToken.None);
            Check(reads==4 && report.Processes.Count==5,"Eseguibile verificato una volta per scansione, anche fra origini diverse");
            Check(report.Processes.Count(p=>p.Name=="host" && p.Group==App.Other)==2 &&
                report.Processes.Single(p=>p.Category==ProcessCategory.Review).Live.Single().Id==12,"Stesso nome in due cartelle, identità separate");
            Check(report.Other==70 && report.Child==10 && report.Direct==10 && report.Processes.Single(p=>p.Name=="idleApp").Live.Single().Mean==0,
                "Quote CPU indipendenti dalla categoria e istanza inattiva ancora presente");
            string html=Html.Render(report,null);
            Check(html.Contains("Firma &lt;test&gt;") && html.Contains("Solo da verificare") && !html.Contains("Altri processi") &&
                !html.Contains(@"Q:\Example"),"Rapporto categorizzato, filtro HTML ed escape dei dati");
            var serialized=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(report);
            Check(!serialized.Contains("ImagePath") && !serialized.Contains("VerifiedPath") && !serialized.Contains("Q:") &&
                serialized.Contains("Category"),"Categorie salvate senza percorsi operativi");
            bool stopped=false;
            try { ProcessCategory.Classify(report.Processes,SignatureReader.Read,new CancellationToken(true)); }
            catch(OperationCanceledException){stopped=true;}
            Check(stopped,"Verifica delle firme annullabile");
            Check(FileCheck.Interpret(-1,0)==FileCheck.NoProvider &&
                FileCheck.Interpret(0,0).Contains("Nessuna minaccia") && FileCheck.Interpret(0,1).Contains("Nessuna minaccia"),
                "Errore distinto dall’assenza di rilevazioni AMSI");
            Check(FileCheck.Interpret(0,2).Contains("non conclusivo") && FileCheck.Interpret(0,16384).Contains("bloccato") &&
                FileCheck.Interpret(0,32768).Contains("Minaccia rilevata"),"Risultati simulati del provider e blocco amministrativo");
            var wrong=new Work {VerifiedPath=Application.ExecutablePath,FileId="altro"};
            Check(FileCheck.Scan(wrong)==FileCheck.FileChanged,"Un file sostituito non è inviato al provider");
            Check(SignatureReader.Read(@"\\example.invalid\test\demo.exe").Status=="Unknown","Percorso di rete escluso prima della lettura");
        }
        static void DemoCategories(Report report)
        {
            foreach(var p in report.Processes)
            {
                if(p.Name=="MsMpEng")p.Name="explorer";
                if(p.Name=="Battle.net")p.Name="UtilityDemo";
                p.PeakRamMiB=p.Name=="blender"?(p.MaxCount>1?6400:898):p.Name=="explorer"?244:137;
                p.ReadMiBs=p.Name=="UtilityDemo"?7.25:p.Name=="blender"?2.5:0.25;
                p.WriteMiBs=p.Name=="UtilityDemo"?1.5:0.125;
                bool os=p.Name=="explorer";
                string publisher=os?"Microsoft Windows":p.Name=="blender"?"Blender Foundation":p.Name=="codex"?"OpenAI":"Microsoft Corporation";
                string path=os?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe") :
                    @"Q:\Esempio\"+p.Name+".exe";
                ProcessCategory.ClassifyOne(p,new SignatureResult{
                    Status=p.Name=="UtilityDemo" || p.IsSelf?"Unsigned":"Valid",
                    Publisher=publisher,FinalPath=path,FileId="demo",MicrosoftRoot=os || p.Name=="pwsh"});
            }
        }

        static void Resources(string folder)
        {
            const long mb=1048576;
            var a=new Sample {Time=100000000,Free=1,Commit=95,Idle=0};
            var b=new Sample {Time=110000000,Free=9,Commit=60,Idle=10000000};
            var c=new Sample {Time=140000000,Free=10,Commit=40,Idle=40000000};
            foreach(var sample in new[]{a,b,c})
            {
                Put(sample,90,0,"demo",1,1000);
                Put(sample,91,0,"demo",2,1000);
                foreach(var p in sample.Procs.Values){p.ReadBytes=p.WriteBytes=0;}
            }
            a.Procs[90].RamBytes=60*mb; a.Procs[91].RamBytes=40*mb;
            b.Procs[90].RamBytes=5*mb; b.Procs[91].RamBytes=80*mb;
            c.Procs[90].RamBytes=55*mb; c.Procs[91].RamBytes=30*mb;
            b.Procs[90].ReadBytes=3*mb; b.Procs[91].WriteBytes=mb;
            c.Procs[90].ReadBytes=4*mb; c.Procs[91].WriteBytes=2*mb;
            Put(a,92,0,"old",10,0);
            a.Procs[92].ReadBytes=900*mb;
            Put(b,92,0,"new",105000000,0);
            b.Procs[92].ReadBytes=8*mb; b.Procs[92].WriteBytes=0;
            Put(b,93,0,"reset",100000001,0);
            b.Procs[93].ReadBytes=2*mb; b.Procs[93].WriteBytes=0;
            Put(c,93,0,"reset",100000001,0);
            c.Procs[93].ReadBytes=mb; c.Procs[93].WriteBytes=0;
            a.Disks["A"]=new DiskSample {Time=1,Idle=0,Ops=0,Latency=0,Freq=10000000};
            b.Disks["A"]=new DiskSample {Time=10000001,Idle=8000000,Ops=2,Latency=20000,Freq=10000000};
            c.Disks["A"]=new DiskSample {Time=40000001,Idle=14000000,Ops=10,Latency=420000,Freq=10000000};
            a.Disks["B"]=new DiskSample {Time=1,Idle=0};
            b.Disks["B"]=new DiskSample {Time=1,Idle=0};
            c.Disks["B"]=new DiskSample {Time=2,Idle=-1};
            var report=new Report {Logical=1,Memory=16};
            var analyzer=new Analyzer(report,99);
            analyzer.Add(a,b);analyzer.Add(b,c);analyzer.Finish();
            var main=report.Processes.Single(p=>p.Name=="demo");
            Check(main.PeakRamMiB==100 && main.MaxCount==2,"Picco aggregato delle istanze simultanee, compreso il primo campione");
            Check(report.Free==1 && report.Commit==95 && report.Actions.Any(s=>s.Contains("demo")),"Minimo di RAM e massimo di memoria impegnata fin dalla prima lettura");
            Check(main.ReadMiBs==1 && main.WriteMiBs==0.5 && main.IoMiBs==1.5,"I/O medio pesato su intervalli di durata diversa");
            Check(report.InitialFree==1 && report.Points.All(t=>t.Other==0) && new Measurement().Other<0,
                "Il grafico della RAM include la prima misura e quello senza agenti distingue le letture assenti");
            var ended=report.Processes.Single(p=>p.Name=="new");
            Check(ended.ReadMiBs==2 && ended.Mean==0 && ended.Live.Count==0,"PID riutilizzato e processo con solo I/O uscito prima della fine");
            var reset=report.Processes.Single(p=>p.Name=="reset");
            Check(reset.ReadMiBs==-1 && reset.IoMiBs==-1 && reset.WriteMiBs==0 && reset.PeakRamMiB==-1,"Reset del contatore e memoria assente distinti dallo zero");
            Check(report.Drives.Count==1 && report.Disk==65 && report.Drives.Single().LatencyMs==4.2,
                "Attività pesata sul tempo, latenza pesata sui trasferimenti, basi non valide scartate");
            Check(WindowsProbe.Counter(null)<0 && WindowsProbe.Counter(DBNull.Value)<0 && WindowsProbe.Counter(0)==0,
                "Letture WMI nulle non interpretate come zero");
            var entries=new[]{main,reset,ended};
            Check(MainWindow.OrderProcesses(entries,5,true).First()==ended && MainWindow.OrderProcesses(entries,5,false).Last()==reset &&
                MainWindow.OrderProcesses(entries,4,false).First()==main,"Ordinamento delle risorse numerico con valori assenti in coda");
            Check(App.Ram(2048)=="2 GiB" && App.Rate(0.5)=="512 KiB/s" && App.Rate(-1)=="n.d.","Unità di misura leggibili");
            var data=new System.Web.Script.Serialization.JavaScriptSerializer();
            var legacy=data.Deserialize<Work>("{\"Name\":\"old\",\"Mean\":8}");
            Check(legacy.PeakRamMiB==-1 && legacy.IoMiBs==-1 && data.Deserialize<Work>(data.Serialize(main)).IoMiBs==1.5,
                "Cronologia senza misure inventate e nuovo formato rileggibile");
            var html=Html.Render(report,null);
            Check(html.Contains("RAM privata di picco") && html.Contains("Senza agenti") && html.Contains("512 KiB/s") &&
                html.Contains("1,5 MiB/s"),"Rapporto risorse con e senza agenti, lettura e scrittura");
            report.Disk=95; report.Drives[0].Busy=95;
            report.Interpret();
            Check(report.Actions.Any(text=>text.Contains("4,2 ms") && text.Contains("new") && text.Contains("rete")),
                "La diagnosi distingue latenza del disco e attività I/O del processo");
            string test=Path.Combine(folder,"impronta.txt");
            File.WriteAllBytes(test,new byte[]{97,98,99});
            var source=new Work {VerifiedPath=test};
            using(var f=File.OpenRead(test))source.FileId=FileCheck.Identity(f.SafeFileHandle);
            string hash=FileFingerprint.Compute(source);
            Check(hash=="BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD" &&
                FileFingerprint.Matches(hash,hash.ToLowerInvariant()) && !FileFingerprint.Matches(hash,"000"),
                "SHA-256 locale e confronto con un valore di riferimento");
            File.AppendAllText(test,"def");
            bool stopped=false;
            try { FileFingerprint.Compute(source); } catch(IOException){ stopped=true; }
            Check(stopped,"Impronta interrotta se il file è cambiato");
        }

        static void Timing()
        {
            var r = new Report { Logical=1 };
            var analyzer = new Analyzer(r,99);
            var a = new Sample { Time=1,Idle=0 };
            var b = new Sample { Time=10000001,Idle=0 };
            var c = new Sample { Time=40000001,Idle=30000000 };
            analyzer.Add(a,b);analyzer.Add(b,c);analyzer.Finish();
            Check(r.Cpu==25 && r.Peak==100 && r.Unknown==25,"Media pesata e quota senza attribuzione");
            Check(r.Free==-1 && r.Disk==-1 && App.Pc(r.Disk)=="n.d.","Dati assenti distinti da uno zero misurato");
            bool stopped=false;
            try { analyzer.Add(b,b); } catch(InvalidOperationException) { stopped=true; }
            Check(stopped,"Rifiuto di tempi incoerenti");
            r.Memory=16; r.Free=0.8; r.Paging=false; r.Disk=96; r.Interpret();
            Check(r.Finding.Contains("memoria") && r.Finding.Contains("disco") && r.Actions.Count==3,"Pressione su memoria e disco");
        }
        static void Capture(Form win,string name)
        {
            Application.DoEvents();
            using (var bmp=new Bitmap(win.ClientSize.Width,win.ClientSize.Height))
            {
                win.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                bmp.Save(Path.Combine("build",name+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        static void Snapshot(Journal j,string name, Report fresh=null,TemperatureReport temperatures=null)
        {
            using (var win = new MainWindow(j))
            {
                win.FormBorderStyle=FormBorderStyle.None;
                win.ShowInTaskbar=false;
                win.StartPosition=FormStartPosition.Manual;
                win.Location=new Point(-30000,-30000);
                win.Opacity=0;
                win.Show();
                if(temperatures!=null) win.PreviewTemperatures(temperatures);
                if(fresh != null)
                {
                    win.ShowFresh(fresh);
                    var table = Children<DataGridView>(win).Single(c=>c.Visible);
                    table.Rows[0].Selected = true;
                    Check(Children<Button>(win).Single(b=>b.Text=="Termina processo…").Enabled,"Comando disponibile sulla riga della nuova scansione");
                }
                Capture(win,name);
                if(fresh!=null)
                {
                    for(int i=1;i<=3;i++)
                    {
                        win.SelectMetric(i);
                        Capture(win,"grafico-"+i);
                    }
                    win.SelectMetric(0);
                    Check(Children<Panel>(win).Any(c=>c.AccessibleName=="Grafico · Utilizzo CPU"),"Quattro grafici nella scheda Analisi");
                }
                if(fresh!=null || temperatures!=null)
                {
                    var chart=(Control)typeof(MainWindow).GetField(fresh!=null?"analysisChart":"chart",
                        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(win);
                    var pointer=typeof(Control).GetMethod("OnMouseMove",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                    pointer.Invoke(chart,new object[] {new MouseEventArgs(MouseButtons.None,0,chart.Width/3,chart.Height/2,0)});
                    Capture(win,name+"-dettaglio");
                    typeof(Control).GetMethod("OnMouseLeave",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                        .Invoke(chart,new object[]{EventArgs.Empty});
                }
                if(temperatures!=null || name=="inizio")
                {
                    win.MinimumSize=Size.Empty;
                    win.ClientSize=new Size(850,570);
                    Capture(win,name+"-compatto");
                }
                var controls = win.Controls.Cast<Control>().SelectMany(o=>o.Controls.Cast<Control>()).OfType<Button>().ToList();
                var log=controls.Single(o=>o.Text=="Registro");
                log.PerformClick(); Application.DoEvents();
                if(fresh!=null)
                {
                    Capture(win,"registro");
                    var search=Children<TextBox>(win).Single(c=>c.Visible && c.Parent.Parent.Controls.OfType<DataGridView>().Any());
                    search.Text="NESSUNA CORRISPONDENZA";
                    Check(Children<DataGridView>(win).All(c=>!c.Visible),"Ricerca senza risultati nel registro");
                    search.Text="confronto";
                    Check(Children<DataGridView>(win).Single(c=>c.Visible).Rows.Count==1,"Ricerca nel registro senza distinzione di maiuscole");
                }
                var hist=controls.Single(o=>o.Text=="Cronologia");
                hist.PerformClick(); Application.DoEvents();
                if(fresh!=null)
                {
                    Capture(win,"cronologia");
                    var search=Children<TextBox>(win).Single(c=>c.Visible);
                    search.Text=App.Local(fresh.Started);
                    var table=Children<DataGridView>(win).Single(c=>c.Visible);
                    Check(table.Rows.Count==1 && ((Report)table.Rows[0].Tag).Id==fresh.Id,"Ricerca per data nella cronologia");
                    controls.Single(o=>o.Text=="Analisi").PerformClick();
                    win.ClientSize=new Size(866,608);
                    Capture(win,"compact");
                    var review=Children<Button>(win).Single(c=>c.AccessibleName=="Mostra solo i processi da verificare");
                    review.PerformClick();
                    var reviews=Children<DataGridView>(win).Single(c=>c.Visible);
                    Check(reviews.Rows.Count==1 && ((Work)reviews.Rows[0].Tag).Category==ProcessCategory.Review,"Filtro rapido delle verifiche");
                    var candidate=(Work)reviews.Rows[0].Tag;
                    using(var detail=win.EvidenceDialog(candidate,true))
                    {
                        detail.FormBorderStyle=FormBorderStyle.None;
                        detail.StartPosition=FormStartPosition.Manual;
                        detail.Location=new Point(-30000,-30000);detail.Opacity=0;
                        detail.Show();Capture(detail,"verifica");
                        Check(Children<Button>(detail).Single(c=>c.Text=="Mostra file").Enabled,"Dettagli del file della scansione corrente");
                        detail.Close();
                    }
                    using(var old=win.EvidenceDialog(candidate,false))
                        Check(!Children<Button>(old).Single(c=>c.Text=="Mostra file").Enabled &&
                            !Children<Button>(old).Single(c=>c.Text=="Controlla con antivirus").Enabled,"Nessun percorso attivo dalla cronologia");
                    var query=Children<TextBox>(win).Single(c=>c.Visible);
                    query.Text="nessuna-corrispondenza";
                    Check(reviews.Rows.Count==0 && !Children<Button>(win).Single(b=>b.Text=="Dettagli").Enabled,
                        "Nessuna azione sulla selezione di una ricerca vuota");
                    query.Text="utiliTY";
                    Check(reviews.Rows.Count==1,"Ricerca per nome e filtro per categoria combinati");
                    query.Clear();
                    win.SetProcessFilter(App.Other);
                    win.SortProcesses(5);
                    Check(((Work)reviews.Rows[0].Tag).Name=="UtilityDemo" && reviews.SelectedRows.Count==0,
                        "Ordine per I/O senza preselezionare un processo");
                    query.Text="founDAtion";
                    Check(reviews.Rows.Count==1 && ((Work)reviews.Rows[0].Tag).Name=="blender","Ricerca per editore");
                    query.Clear();
                    Check(Children<DataGridView>(win).Single(c=>c.Visible).Rows.Cast<DataGridViewRow>().All(
                        row=>((Work)row.Tag).Group==App.Other),"Filtro della tabella compatta per origine");
                }
                win.Close();
            }
            Check(true,"Rendering e navigazione · " + name);
        }

        // These short-lived instances of the test binary own no user data. They
        // expire independently even if the assertions fail or the test runner exits.
        sealed class DummyWindow : Form
        {
            readonly System.Windows.Forms.Timer expiry = new System.Windows.Forms.Timer { Interval=20000 };
            protected override bool ShowWithoutActivation { get { return true; } }
            protected override CreateParams CreateParams
            {
                get { var p=base.CreateParams; p.ExStyle=(p.ExStyle | 0x80) & ~0x40000; return p; }
            }
            public DummyWindow()
            {
                StartPosition=FormStartPosition.Manual;
                Location=new Point(-30000,-30000);
                Opacity=0;
                Text="Dial AI EX · processo temporaneo del test";
                expiry.Tick += delegate { Close(); };
                expiry.Start();
            }
            protected override void Dispose(bool disposing) { if(disposing) expiry.Dispose(); base.Dispose(disposing); }
        }
        static System.Collections.Generic.IEnumerable<T> Children<T>(Control root) where T:Control
        {
            foreach(Control child in root.Controls)
            {
                if(child is T) yield return (T)child;
                foreach(var c in Children<T>(child)) yield return c;
            }
        }
        static Proc Owned(Process p)
        {
            return new Proc { Id=p.Id, Name=p.ProcessName, Born=p.StartTime.ToUniversalTime().ToFileTimeUtc() };
        }
        static bool WorkerReady(Process p)
        {
            // Some machines report a PID before Windows can enumerate the first module.
            p.Refresh();
            if(p.HasExited)return false;
            try
            {
                var module=p.MainModule;
                return module!=null && module.FileName==Application.ExecutablePath;
            }
            catch(System.ComponentModel.Win32Exception){return false;}
        }
        static bool Ours(Process p, Instance item)
        {
            return !p.HasExited && item.Id==p.Id && item.Born==p.StartTime.ToUniversalTime().ToFileTimeUtc()
                && item.Name==p.ProcessName && WorkerReady(p);
        }
        static void VerifyControls(Journal j)
        {
            var sample=new Sample();
            Put(sample,77,0,"codex",1,0);
            Put(sample,78,77,"demo",2,0);
            Put(sample,79,0,"demo-helper",3,0);
            Put(sample,80,0,"demo",4,0);
            var match=WindowsProbe.MatchRunning(sample,"DEMO","check",0,p=>p.Id==80?null:@"Q:\Test\demo.exe").Single();
            Check(match.Id==78 && match.Scan=="check" && match.Mean<0 && ProcessControl.ExtraProtection(match),
                "Verifica attuale con nome esatto, percorso leggibile e protezione degli agenti");
            sample.Procs.Remove(77);
            Check(ProcessControl.ExtraProtection(WindowsProbe.MatchRunning(sample,"demo","check",0,
                p=>p.Id==80?null:@"Q:\Test\demo.exe",true).Single()),
                "La protezione degli agenti resta attiva anche se il genitore non è più visibile");
            var testA=new Sample {Time=100000000};
            var testB=new Sample {Time=110000000};
            Put(testB,81,0,"Dial-AI-EX",100000001,1000000);
            Put(testB,82,0,"Dial-AI-EX",100000002,2000000);
            var dual=new Report {Logical=1};
            var testEngine=new Analyzer(dual,0,p=>p.Id==81?typeof(Analyzer).Assembly.Location:@"Q:\Other\Dial-AI-EX.exe");
            testEngine.Add(testA,testB);testEngine.Finish();
            Check(dual.Diagnostic==10 && dual.Other==20,"Seconda istanza della stessa app distinta dall’omonimo in altra cartella");
            var fake = new Proc { Id=60001, Born=12345678, Name="blender" };
            Check(ProcessControl.ExtraProtection(new Instance(fake,App.Other,"",false)),"Blender protetto anche senza genitore");
            fake.Name="python";
            Check(ProcessControl.ExtraProtection(new Instance(fake,App.Child,"",false)),"Lavori degli agenti protetti");
            fake.Name="lsass";
            Check(ProcessControl.Block(new Instance(fake,App.Other,"",false))!=null,"Processo di sistema non selezionabile");
            fake.Name="RustDesk";
            Check(ProcessControl.Block(new Instance(fake,App.Other,"",false))!=null,"Assistenza remota protetta");
            using(var me=Process.GetCurrentProcess())
                Check(ProcessControl.Block(new Instance(Owned(me),App.Other,"",false))!=null,"Impossibile terminare la diagnostica stessa");

            using(var first=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--temporary-worker") {UseShellExecute=false,CreateNoWindow=true}))
            using(var second=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--temporary-window") {UseShellExecute=false,CreateNoWindow=true}))
            using(var win=new MainWindow(j))
            {
                win.ShowInTaskbar=false; win.StartPosition=FormStartPosition.Manual;
                win.Location=new Point(-30000,-30000); win.Opacity=0; win.Show();
                Application.DoEvents();
                var manage=Children<Button>(win).Single(button=>button.Text=="Termina processo…");
                var table=Children<DataGridView>(win).Single(c=>c.Visible);
                table.ClearSelection();
                manage.PerformClick();
                Check(table.SelectedRows.Count==0 && Children<Label>(win).Any(l=>l.Text.Contains("Seleziona la riga del programma")),
                    "Senza selezione il pulsante spiega come scegliere la riga senza decidere per l’utente");
                table.Rows[0].Selected=true;
                var stored=(Work)table.Rows[0].Tag;
                Check(manage.Enabled && stored.Live.Count==0,"Rapporto salvato senza identità operative, ricerca disponibile");
                Check(SpinWait.SpinUntil(()=>WorkerReady(first) && WorkerReady(second) &&
                    second.MainWindowHandle!=IntPtr.Zero,10000),"Entrambi i processi di prova sono pronti e appartengono al test");
                var ownA=Owned(first); var ownB=Owned(second);
                stored.Name=ownA.Name;
                var snapshot=new Sample();
                snapshot.Procs[ownA.Id]=ownA;
                win.TestLookup=(name,id)=>WindowsProbe.MatchRunning(snapshot,name,id,0,ProcessControl.ImagePath);
                bool opened=false,unselected=false,active=false,cancelled=false;
                using(var timer=new System.Windows.Forms.Timer {Interval=50})
                {
                    timer.Tick+=delegate {
                        var screen=win.OwnedForms.OfType<MainWindow.ProcessDialog>().FirstOrDefault();
                        if(screen==null || !screen.Visible)return;
                        timer.Stop();
                        try
                        {
                            opened=true;
                            var entries=Children<DataGridView>(screen).Single();
                            var end=Children<Button>(screen).Single(o=>o.Text=="Termina processo");
                            unselected=entries.RowCount==1 && entries.SelectedRows.Count==0 && !end.Enabled;
                            if(!unselected)return;
                            screen.TestConfirmation=(item,hard)=>{cancelled=hard && Ours(first,item);return false;};
                            entries.Rows[0].Selected=true;
                            active=end.Enabled && ((Instance)entries.Rows[0].Tag).ImagePath==Application.ExecutablePath;
                            end.PerformClick();
                        }
                        finally { screen.Close(); }
                    };
                    timer.Start();
                    manage.PerformClick();
                }
                Check(opened && unselected,"Il pulsante principale apre il controllo attuale senza preselezionare neanche il PID unico");
                Check(active && cancelled && !first.HasExited && stored.Live.Count==0,"Annullamento dalla cronologia senza modificare il rapporto o il processo");
                snapshot.Procs.Clear();
                using(var empty=new MainWindow.ProcessDialog(win,stored))
                {
                    empty.Opacity=0;empty.Show(win);Application.DoEvents();
                    Check(!Children<Button>(empty).Single(o=>o.Text=="Termina processo").Enabled &&
                        Children<Label>(empty).Any(l=>l.Text.Contains("Nessuna istanza verificabile")),
                        "Processo assente spiegato nella finestra, terminazione bloccata");
                    empty.Close();
                }
                var a=new Sample { Time=DateTime.UtcNow.ToFileTimeUtc(), Idle=10 };
                var b=new Sample { Time=a.Time+10000000, Idle=10 };
                Put(a,ownA.Id,0,ownA.Name,ownA.Born,0);
                Put(a,ownB.Id,0,ownB.Name,ownB.Born,0);
                Put(b,ownA.Id,0,ownA.Name,ownA.Born,0);
                Put(b,ownB.Id,0,ownB.Name,ownB.Born,2500000);
                var r=new Report { Logical=1 };
                var analyzer=new Analyzer(r,0);
                analyzer.Add(a,b); analyzer.Finish();
                var row=r.Processes.Single();
                var target=row.Live.Single(x=>x.Id==first.Id);
                var sibling=row.Live.Single(x=>x.Id==second.Id);
                Check(Ours(first,target) && Ours(second,sibling) && target.Mean==0 && sibling.Mean==25,
                    "Due istanze create apposta, una con CPU a zero");
                bool asked=false;
                Func<bool> never=delegate { asked=true; return false; };
                var stale=new Instance(new Proc {Id=ownA.Id,Name=ownA.Name,Born=ownA.Born+1},App.Other,r.Id,false);
                ProcessControl.Execute(j,stale,true,false,never);
                Check(!asked && !first.HasExited && j.Recent(1).Single().Kind=="Bloccato","Un PID con orario diverso viene bloccato");
                var changed=new Instance(ownA,App.Other,r.Id,false){Row=new Work {ImagePath=@"Q:\Other\demo.exe"}};
                ProcessControl.Execute(j,changed,true,false,never);
                Check(!asked && !first.HasExited && j.Recent(1).Single().Text.Contains("percorso"),"Percorso diverso bloccato prima della conferma");
                var guarded=new Instance(ownA,App.Child,r.Id,false);
                ProcessControl.Execute(j,guarded,true,false,never);
                Check(!asked && !first.HasExited && j.Recent(1).Single().Text.Contains("Protezione attiva"),"Nessuna azione su un discendente protetto");
                bool hasWindow;
                var reason=ProcessControl.Inspect(target,out hasWindow);
                Check(reason==null && !hasWindow,"Identità e permessi del processo temporaneo · "+(reason??"verificati"));
                ProcessControl.Execute(j,target,true,false,never);
                Check(asked && !first.HasExited && j.Recent(1).Single().Kind=="Annullamento","Annullamento senza conseguenze");
                win.ShowFresh(r);
                table.Rows[0].Selected=true;
                Check(manage.Enabled,"Riga attuale gestibile");
                using(var dialog=new MainWindow.ProcessDialog(win,row))
                {
                    dialog.TestConfirmation=(item,hard)=>hard ? Ours(first,item) : Ours(second,item);
                    dialog.StartPosition=FormStartPosition.Manual;
                    dialog.Location=new Point(-30000,-30000);
                    dialog.Opacity=0; dialog.Show(win); Application.DoEvents();
                    var grid=Children<DataGridView>(dialog).Single();
                    var force=Children<Button>(dialog).Single(o=>o.Text=="Termina processo");
                    var graceful=Children<Button>(dialog).Single(o=>o.Text=="Chiedi chiusura");
                    Check(grid.SelectedRows.Count==0 && !force.Enabled && !graceful.Enabled,"Nessuna scelta automatica tra più istanze");
                    var targetRow=grid.Rows.Cast<DataGridViewRow>().Single(o=>ReferenceEquals(o.Tag,target));
                    targetRow.Tag=guarded;
                    targetRow.Selected=true;
                    Application.DoEvents();
                    var protection=Children<CheckBox>(dialog).Single();
                    Check(protection.Visible && !protection.Checked && !force.Enabled && !graceful.Enabled,
                        "Protezione aggiuntiva attiva all’apertura");
                    protection.Checked=true;
                    Check(force.Enabled && !first.HasExited,"L'autorizzazione da sola non termina il processo di prova");
                    grid.ClearSelection();
                    Check(!protection.Checked && !force.Enabled,"Autorizzazione azzerata al cambio di selezione");
                    targetRow.Tag=target;
                    grid.Rows.Cast<DataGridViewRow>().Single(o=>ReferenceEquals(o.Tag,target)).Selected=true;
                    Application.DoEvents();
                    Check(force.Enabled && !graceful.Enabled,"Processo temporaneo senza finestra");
                    using (var bmp=new Bitmap(dialog.Width,dialog.Height))
                    {
                        dialog.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                        bmp.Save(Path.Combine("build","scelta-test.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                    force.PerformClick();
                    Check(first.WaitForExit(2500) && target.Ended && !second.HasExited && !force.Enabled,
                        "Terminata solo la prima istanza temporanea dal pulsante dell'app");
                    Check(j.Recent(2).First().Kind=="Intervento" && j.Recent(2).Last().Kind=="Richiesta" &&
                        j.Recent(2).All(x=>x.Scan==r.Id),"Richiesta ed esito associati alla scansione");
                    Check(SpinWait.SpinUntil(()=>{second.Refresh();return second.MainWindowHandle!=IntPtr.Zero;},3000),
                        "Finestra del secondo processo di prova disponibile");
                    grid.Rows.Cast<DataGridViewRow>().Single(o=>ReferenceEquals(o.Tag,sibling)).Selected=true;
                    Application.DoEvents();
                    Check(graceful.Enabled,"Richiesta di chiusura disponibile solo con finestra");
                    graceful.PerformClick();
                    Check(second.WaitForExit(2500) && sibling.Ended && second.ExitCode==0 && j.Recent(1)[0].Text.Contains("Chiusura verificata"),
                        "Seconda istanza temporanea chiusa normalmente senza forzatura");
                    dialog.Close();
                }
                win.Close();
            }
        }

        // Recreate a reused WinForms buffer after the temperature labels were drawn.
        // DrawToBitmap alone starts with a clean surface and cannot expose this defect.
        static byte[] DrawOver(Control control,bool reuse,Color background)
        {
            using(var bmp=new Bitmap(control.Width,control.Height))
            using(var data=new MemoryStream())
            {
                using(var g=Graphics.FromImage(bmp))
                {
                    g.Clear(reuse ? Color.Magenta : background);
                    if(reuse) UI.Text(g,"39 °C  120 s",control.Font,UI.Accent,control.ClientRectangle);
                    using(var paint=new PaintEventArgs(g,control.ClientRectangle))
                    {
                        var method=control.GetType().GetMethod("OnPaint",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                        method.Invoke(control,new object[]{paint});
                    }
                }
                bmp.Save(data,System.Drawing.Imaging.ImageFormat.Bmp);
                return data.ToArray();
            }
        }

        static bool CleanRedraw(Control item,Color background)
        {
            return DrawOver(item,true,background).SequenceEqual(DrawOver(item,false,background));
        }

        static void VerifyRedraw(Journal demo)
        {
            using(var win=new MainWindow(demo))
            {
                win.FormBorderStyle=FormBorderStyle.None;
                win.ShowInTaskbar=false;
                win.StartPosition=FormStartPosition.Manual;
                win.Location=new Point(-30000,-30000);
                win.Opacity=0;
                win.Show();
                win.PreviewTemperatures(new TemperatureReport());
                var buttons=Children<DialButton>(win).ToArray();
                var tabs=buttons.Where(b=>b.Kind==ActionStyle.Sidebar).ToArray();
                var times=buttons.Where(b=>b.Kind==ActionStyle.Segment).ToArray();
                float scale;
                using(var graphics=win.CreateGraphics()) scale=graphics.DpiX/96f;
                Check(tabs.Length==5 && tabs.All(b=>CleanRedraw(b,UI.Rail)),"Menu senza residui di temperatura sullo sfondo riutilizzato");
                Check(times.Length==4 && times.All(b=>CleanRedraw(b,UI.Rail)),"Durate senza numeri sovrapposti, inclusi angoli e stato attivo");
                foreach(var b in times) b.PerformClick();
                tabs.Single(b=>b.Text=="Analisi").PerformClick();
                win.MinimumSize=Size.Empty;
                win.ClientSize=new Size((int)(850*scale),(int)(570*scale));
                Application.DoEvents();
                Check(tabs.All(b=>b.Compact && CleanRedraw(b,UI.Rail)) && times.All(b=>CleanRedraw(b,UI.Rail)),
                    "Menu compatto dopo cambi di pagina, durata e dimensioni");
                win.ClientSize=new Size((int)(1220*scale),(int)(814*scale));
                tabs.Single(b=>b.Text=="Temperature").PerformClick();
                Application.DoEvents();
                Check(tabs.All(b=>!b.Compact && CleanRedraw(b,UI.Rail)) && times.All(b=>CleanRedraw(b,UI.Rail)),
                    "Ritorno alle temperature a larghezza normale");
            }
            using(var host=new PanelEx(true) { Fill=UI.Surface })
            using(var control=new SwitchBox { Width=350,Height=30,Text="Controllo" })
            {
                host.Controls.Add(control);
                Check(CleanRedraw(control,UI.Surface),"Interruttore ridisegnato sul fondo della scheda");
            }
        }

        static void VerifyAutomatic(Journal demo)
        {
            string path="";
            int extracted=SensorSetup.WithVerifiedSetup(p=>{
                path=p;
                using(var file=File.OpenRead(p))
                    return Path.GetFileName(p)=="Dial-AI-EX-Sensori.msi" && SensorSetup.Matches(file,SensorDigest.Value) ? 1 : 0;
            },true);
            Check(extracted==1 && !File.Exists(path),"Pacchetto del servizio integrato e verificato senza installazione");
            Check(!AutomaticSensors.IsReader(new Proc { Id=2, Name="DialEXSensors" }),"Un nome identico non identifica il servizio");
            int pid;
            using(var me=Process.GetCurrentProcess()) pid=me.Id;
            var name="DialEX-Test-"+Guid.NewGuid().ToString("N");
            using(var publisher=new SensorPublisher(name))
            {
                publisher.Start();
                for(int i=0;i<3;i++)
                {
                    var frame=AutomaticSensors.Read(name,pid);
                    Check(frame.Has(Thermal.Cpu) && frame.Has(Thermal.Board) && frame.Sensors.Count==2 &&
                        frame.Sensors.All(s=>s.Source=="Dial AI EX · servizio"),"Riconnessione automatica al servizio di prova "+(i+1));
                }
                bool refused=false;
                try { AutomaticSensors.Read(name,pid+1); } catch(InvalidDataException) { refused=true; }
                Check(refused,"Risposta di un processo diverso dal servizio ignorata");
                Check(AutomaticSensors.Read(name,pid).Has(Thermal.Board),"Lettore ancora disponibile dopo una disconnessione anticipata");
            }
            var interactive=new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.InteractiveSid,null);
            var localSystem=new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.LocalSystemSid,null);
            var rules=SensorPublisher.Access(localSystem).GetAccessRules(true,false,typeof(System.Security.Principal.SecurityIdentifier));
            var local=rules.Cast<System.IO.Pipes.PipeAccessRule>().Single(r=>r.IdentityReference.Equals(interactive));
            Check((local.PipeAccessRights & (System.IO.Pipes.PipeAccessRights.WriteData | System.IO.Pipes.PipeAccessRights.CreateNewInstance))==0 &&
                rules.Cast<System.IO.Pipes.PipeAccessRule>().Any(r=>r.AccessControlType==System.Security.AccessControl.AccessControlType.Deny &&
                    ((System.Security.Principal.SecurityIdentifier)r.IdentityReference).IsWellKnown(System.Security.Principal.WellKnownSidType.NetworkSid)),
                "Lettura per utenti interattivi, nessuna scrittura o creazione di istanze, accesso di rete escluso");
            using(var win=new MainWindow(demo))
            using(var dialog=win.MakeSensorDialog(DriverState.Running,false,false,true))
            {
                dialog.FormBorderStyle=FormBorderStyle.None;
                dialog.StartPosition=FormStartPosition.Manual;
                dialog.Location=new Point(-30000,-30000);dialog.Opacity=0;
                dialog.Show();
                Check(Children<Button>(dialog).Any(b=>b.Text=="Gestisci nelle app") &&
                    !Children<Button>(dialog).Any(b=>b.Text=="Autorizza lettore"),"Nessuna richiesta per sessione col servizio attivo");
                Capture(dialog,"sensori-auto");
            }
        }

        static void VerifySensorSetup(Journal demo)
        {
            string path=null;
            int result=SensorSetup.WithVerifiedSetup(p=>{
                path=p;
                return File.Exists(p) && Path.GetFileName(p)=="PawnIO_setup.exe" ? 7 : 0;
            });
            Check(result==7 && !File.Exists(path) && !Directory.Exists(Path.GetDirectoryName(path)),
                "Installer originale verificato per firma e SHA-256, rimosso senza avviarlo");
            using(var wrong=new MemoryStream(new byte[]{1,2,3}))
                Check(!SensorSetup.Matches(wrong),"Rifiuto di un pacchetto diverso");
            Check(SensorResources.Notices().Contains("PawnIO Setup "+SensorSetup.Version),"Attribuzione dell’installer incorporato");
            Check(SensorSetup.Hint(DriverState.Missing,false).Contains("installazione") &&
                SensorSetup.Hint(DriverState.Stopped,false).Contains("inattivo") &&
                SensorSetup.Hint(DriverState.Running,false).Contains("autorizza") &&
                SensorSetup.Hint(DriverState.Running,true).Contains("privilegi elevati"),"Indicazioni distinte per driver e permessi");
            var acpi=new ThermalFrame();
            ThermalZones.AddZone(acpi,@"ACPI\ThermalZone\CPUZ_0",3182,true);
            ThermalZones.AddZone(acpi,@"ACPI\ThermalZone\MBRD_1",3002,true);
            ThermalZones.AddZone(acpi,@"\_TZ.TZ00",3182,true);
            ThermalZones.AddZone(acpi,@"\_TZ.GPU",3250,true);
            Check(acpi.Sensors.Count==2 && acpi.Has(Thermal.Cpu) && acpi.Has(Thermal.Board) &&
                Math.Abs(acpi.Sensors.First().Current.Value-45)<0.2,"Zone ACPI con suffisso, conversione da decimi di kelvin e scarto zona generica");
            var frame=new ThermalFrame();
            PublishedSensors.Add(frame,"CPU (Tctl/Tdie)","57,8 °C","1");
            PublishedSensors.Add(frame,"Motherboard","86.0 °F","2");
            PublishedSensors.Add(frame,"System","1150 RPM","3");
            PublishedSensors.Add(frame,"GPU Temperature","46 °C","4");
            PublishedSensors.Add(frame,"CPU Package","60","5");
            PublishedSensors.Add(frame,"CPU Package Limit","60 °C","6");
            PublishedSensors.Add(frame,"Core","45 °C","7");
            PublishedSensors.Add(frame,"PCH","43 °C","8");
            Check(frame.Sensors.Count==3 && frame.Sensors[0].Current==57.8 && frame.Sensors[1].Current==30 &&
                frame.Has(Thermal.Gpu),"Esportazione Gadget in °C e °F, esclusione dei nomi e delle unità ambigue");
            DateTime now=DateTime.UtcNow;
            Check(PublishedSensors.Fresh(now.AddSeconds(-2),now) && !PublishedSensors.Fresh(now.AddSeconds(-13),now) &&
                !PublishedSensors.Fresh(now.AddSeconds(1),now),"Esportazioni obsolete o future scartate");
            var socket=new ThermalFrame();
            socket.Add(Thermal.Board,"SuperIO","CPU", "LHM",37);
            socket.Add(Thermal.Board,"SuperIO","CPU Socket","LHM",34);
            socket.Add(Thermal.Board,"SuperIO","System #1","LHM",30);
            Check(socket.NeedsProcessor && socket.Sensors[0].Sensor!=socket.Sensors[1].Sensor,"Sonde del socket distinte e priorità ridotta");
            socket.AddMissing(frame);
            var summary=new TemperatureReport {Sensors=socket.Sensors};
            Check(!socket.NeedsProcessor && summary.Value(0)==57.8 && summary.Value(1)==30 && summary.Primary(Thermal.Board).Source=="LHM",
                "CPU interna prioritaria rispetto al socket, lettura System conservata");
            Check(SensorSession.Serve(new[]{"--thermal-reader","1","..\\invalid"})==2,"Rifiuto di un identificatore di sessione non valido");
            bool invalid=false;
            try { SensorPacket.Decode(BitConverter.GetBytes(300)); } catch(InvalidDataException) { invalid=true; }
            Check(invalid,"Esclusione dei messaggi oltre il limite di sonde");
            var copy=SensorPacket.Decode(SensorPacket.Encode(acpi));
            Check(copy.Sensors.Count==2 && copy.Sensors[0].Source=="Windows ACPI","Nomi, fonti e misure conservati nel canale locale");
            try
            {
                SensorSession.ConnectTest();
                int id=SensorSession.TestId;
                Check(SensorSession.IsReader(id) && !SensorSession.IsReader(id+1),"Identità del lettore collegato indipendente dal nome");
                var a=new Sample {Time=100000000};
                var b=new Sample {Time=110000000};
                Put(b,id,0,"Dial-AI-EX",100000001,4000000);
                Put(b,id+1,0,"Dial-AI-EX",100000002,3000000);
                var report=new Report {Logical=1};
                var engine=new Analyzer(report,0);
                engine.Add(a,b); engine.Finish();
                Check(report.Diagnostic==40 && report.Other==30 && report.Processes.Single(p=>p.IsSelf).Group==App.Self,
                    "Solo il lettore della sessione è conteggiato nella diagnosi, omonimo distinto");
                for(int i=0;i<2;i++)
                {
                    var sample=new ThermalFrame();
                    sample.Add(Thermal.Gpu,"GPU","GPU Core","LHM",61);
                    SensorSession.Sample(sample);
                    Check(SensorSession.Active && sample.Sensors.Count==3 &&
                        sample.Sensors[1].Current==48 && sample.Sensors[2].Current==33,"Campione dal lettore simulato e GPU nella sessione standard");
                }
            }
            finally { SensorSession.Close(); }
            var last=new ThermalFrame();
            SensorSession.Sample(last);
            Check(!SensorSession.Active && last.Sensors.Count==0,"Nessun dato riciclato dopo la disconnessione");
            using(var win=new MainWindow(demo))
            {
                for(int i=0;i<4;i++)
                using(var dialog=win.MakeSensorDialog(i==0?DriverState.Missing:DriverState.Running,i==3,i==2))
                {
                    dialog.FormBorderStyle=FormBorderStyle.None;
                    dialog.StartPosition=FormStartPosition.Manual;
                    dialog.Location=new Point(-30000,-30000);
                    dialog.Opacity=0;
                    dialog.Show();
                    var expected=new[]{"Installa PawnIO","Autorizza lettore","Scollega lettore","Controlla stato driver"};
                    Check(Children<Button>(dialog).Any(b=>b.Text==expected[i]),"Configurazione · "+expected[i]);
                    Capture(dialog,"sensori-"+i);
                }
            }
        }

        static void VerifyTemperatures(Journal demo,Report report)
        {
            Check(SensorResources.Notices().Contains("Mozilla Public License") && SensorResources.Notices().Contains("HIDSharp"),
                "Licenze e riferimenti ai sorgenti presenti nel programma");
            Check(Thermal.Zone(@"_TZ.TZ00")==null && Thermal.Zone(@"\_TZ.TZ00")==null &&
                Thermal.Zone(@"\_TZ.CPUZ")==Thermal.Cpu && Thermal.Zone(@"\_TZ.MB")==Thermal.Board,
                "Solo le zone termiche esplicitamente identificate sono assegnate");
            var log=new ThermalLog();
            var f=new ThermalFrame();
            f.Add(Thermal.Cpu,"CPU","CPU Core #1 Distance to TjMax","LHM",33);
            f.Add(Thermal.Gpu,"GPU","GPU Core","LHM",double.NaN);
            f.Add(Thermal.Board,"MB","System","LHM",null);
            f.Add(Thermal.Cpu,"CPU","CPU Package","LHM",0);
            f.Add(Thermal.Board,"MB","System","LHM",127);
            Check(f.Sensors.Count==0,"Valori assenti, sentinelle e distanza dal limite escluse");
            f.Add(Thermal.Cpu,"Processore A","Core (Tctl/Tdie)","LHM",56);
            f.Add(Thermal.Cpu,"Processore A","CPU Core #1","LHM",60);
            f.Add(Thermal.Board,"MB A","VRM","LHM",75);
            f.Add(Thermal.Gpu,"GPU A","GPU Hot Spot","LHM",88);
            log.Push(f);
            var first=log.Snapshot();
            Check(first.Value(0)==56 && first.Value(1)==null && first.Value(2)==null,
                "CPU AMD identificata, punto caldo GPU e VRM separati");
            var other=new ThermalFrame();
            SensorReader.External(other,"/lpc/nct6779/temperature/1","Motherboard","WMI",42);
            SensorReader.External(other,"/intelcpu/0/temperature/0","CPU Package","WMI",58);
            SensorReader.External(other,"/gpu-amd/0/temperature/0","GPU Core","WMI",65);
            SensorReader.External(other,"/hdd/0/temperature/0","Temperature","WMI",30);
            f.AddMissing(other);
            log.Push(f);
            var second=log.Snapshot();
            Check(second.Value(0)==56 && second.Value(1)==42 && second.Value(2)==65 && second.Sensors.Count==6,
                "Fonti WMI per i soli sensori mancanti, dischi esclusi");
            var multi=new ThermalFrame();
            multi.Add(Thermal.Gpu,"GPU A","GPU Core","LHM",49);
            multi.Add(Thermal.Gpu,"GPU B","GPU Core","LHM",64);
            multi.Add(Thermal.Board,"SuperIO","System","LHM",36);
            multi.Add(Thermal.Cpu,"CPU","CPU Package","LHM",50);
            multi.Add(Thermal.Cpu,"CPU","CPU Core #1","LHM",62);
            log.Push(multi);
            Check(log.Snapshot().Value(2)==64 && log.Snapshot().Value(0)==50 && log.Snapshot().Value(1)==36,
                "Più GPU, CPU Package prioritario e sensore System");
            log.Push(new ThermalFrame());
            Check(log.Snapshot().Sensors.All(s=>s.Current==null) && !log.Snapshot().Value(2).HasValue,
                "Nessuna vecchia temperatura spacciata per una nuova lettura");
            var again=new ThermalFrame();
            again.Add(Thermal.Gpu,"GPU B","GPU Core","LHM",54);
            log.Push(again);
            var x=log.Snapshot().Primary(Thermal.Gpu);
            Check(x.Count==2 && x.Mean==59 && x.Min==54 && x.Max==64,"Minimo, media e massimo ignorano le letture assenti");
            log.Clear();
            Check(log.Snapshot().Frames==0 && log.Snapshot().Sensors.Count==0,"Azzeramento delle statistiche indipendente dai rapporti");
            for(int i=0;i<65;i++)
            {
                var demoFrame=new ThermalFrame();
                demoFrame.Add(Thermal.Cpu,"CPU dimostrativa","CPU Package","LibreHardwareMonitor",52+7*Math.Sin(i/5.0)+2*Math.Cos(i/1.3));
                demoFrame.Add(Thermal.Board,"Scheda dimostrativa","System","LibreHardwareMonitor",36+2*Math.Sin(i/10.0));
                demoFrame.Add(Thermal.Gpu,"GPU dimostrativa","GPU Core","LibreHardwareMonitor",62+9*Math.Cos(i/8.0)+3*Math.Sin(i/2.0));
                demoFrame.Add(Thermal.Gpu,"GPU dimostrativa","GPU Hot Spot","LibreHardwareMonitor",75+6*Math.Cos(i/8.0));
                log.Push(demoFrame);
            }
            var preview=log.Snapshot();
            for(int i=0;i<preview.Trend.Count;i++) preview.Trend[i].At=new DateTimeOffset(2026,1,2,10,10,0,TimeSpan.FromHours(1)).AddSeconds(i*2).ToString("o");
            preview.At=preview.Trend.Last().At;
            Check(preview.Trend.Count==60 && preview.Sensors.All(z=>z.Count==65),"Grafico limitato e statistiche su tutta la sessione");
            Snapshot(demo,"temperature",null,preview);
            report.Temperatures=preview;
            report.Id=Guid.NewGuid().ToString("N");
            report.Started="2026-01-02T10:35:00+01:00";
            preview.Sensors[0].Device="Esempio <sensore>";
            demo.Save(report,null);
            var restored=demo.History(1).Single();
            Check(restored.Temperatures.Frames==65 && restored.Temperatures.Sensors.Count==4 &&
                File.ReadAllText(demo.HtmlPath(report)).Contains("Esempio &lt;sensore&gt;"),"Temperature e nomi dei dispositivi in HTML e JSON");
            Check(demo.History(2).Last().Temperatures==null,"Compatibilità con i rapporti privi di temperature");
            report.Temperatures=null;
        }
        [STAThread]
        public static int Main(string[] args)
        {
            SensorResources.Register();
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("it-IT");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if(args.Length==3 && args[0]=="--test-reader")
            {
                try { return SensorSession.Serve(args); }
                catch(IOException) { return 0; }
            }
            if (args.Length==1 && args[0]=="--temporary-worker") { Thread.Sleep(20000); return 0; }
            if (args.Length==1 && args[0]=="--temporary-window") { using (var window=new DummyWindow()) Application.Run(window); return 0; }
            try
            {
                var j = new Journal(Path.GetFullPath(Path.Combine("build","test-" + Guid.NewGuid().ToString("N"))));
                VerifyRedraw(j);
                Check(App.Name=="Dial AI EX" && Journal.DataPath(j.Root)==Path.Combine(j.Root,"Dial AI EX"),"Nuova cartella per la prima installazione");
                string legacy=Path.Combine(j.Root,"Scopri Rallentamento EX");
                Directory.CreateDirectory(legacy);
                File.WriteAllText(Path.Combine(legacy,"registro.jsonl"),"{}");
                Check(Journal.DataPath(j.Root)==legacy,"Riutilizzo dell'archivio della versione precedente");
                string former=Path.Combine(j.Root,"Dial EX");
                Directory.CreateDirectory(Path.Combine(former,"Rapporti"));
                File.WriteAllText(Path.Combine(former,"Rapporti","demo.json"),"{}");
                Check(Journal.DataPath(j.Root)==former && File.Exists(Path.Combine(legacy,"registro.jsonl")),
                    "Riutilizzo dell’archivio di Dial EX senza alterare la cronologia precedente");
                string current=Path.Combine(j.Root,App.Name);
                Directory.CreateDirectory(current);
                Check(Journal.DataPath(j.Root)==former,"Una cartella nuova vuota non nasconde i vecchi rapporti");
                File.WriteAllText(Path.Combine(current,"registro.jsonl"),"{}");
                Check(Journal.DataPath(j.Root)==current,"Precedenza all’archivio di Dial AI EX già utilizzato");
                var previousApp=new Work {Group="Dial EX",Category="Dial EX"};
                ProcessCategory.NormalizeHistory(previousApp);
                Check(previousApp.Category==App.Self && previousApp.Group==App.Self,
                    "I rapporti di Dial EX mantengono la categoria della diagnostica");
                foreach(string product in new[]{"Dial-EX","Dial-AI-EX"})
                    Check(ProcessControl.Block(new Instance(new Proc{Id=50000,Name=product,Born=1},App.Other,"",false))!=null,
                        "Processo della diagnostica protetto anche nello storico · "+product);
                Snapshot(j,"inizio");
                var r=Fixture();
                Timing();
                VerifyCategories();
                Resources(j.Root);
                r.Info.Add("<script>alert('test')</script>");
                j.Save(r,null);
                string html=File.ReadAllText(j.HtmlPath(r));
                Check(html.Contains("<em>Dial AI</em> <b>EX</b>") && !html.Contains("Scopri Rallentamento"),"Nuovo marchio nel rapporto HTML");
                Check(html.Contains("&lt;script&gt;") && !html.Contains("<script>"),"Escape dei dati nel rapporto offline");
                var previous=j.History(1).Single();
                Check(previous.Id==r.Id && previous.Processes.Count==r.Processes.Count,"Salvataggio e rilettura JSON");
                Check(previous.Processes.All(p=>p.Live.Count==0) && !File.ReadAllText(Directory.GetFiles(j.Reports,"*.json").Single()).Contains("\"Born\""),
                    "Le identità attive non sono serializzate nei rapporti");
                r.Id=Guid.NewGuid().ToString("N");
                r.Started="2026-01-02T10:15:00+01:00";
                r.Cpu=95;
                r.Child-=2.5;
                r.Processes[0].Mean-=2.5;
                r.Interpret();
                j.Save(r,previous);
                Check(j.History(2).First().Id==r.Id && r.Compare(previous).Contains("-2,5"),"Ordine cronologico e variazione in punti percentuali");
                j.Add("Intervento","Verifica\nseconda riga","123");
                j.Add("Proposta","Misura di prova","");
                Check(j.Recent(2).Last().Text.Contains("\n") && File.ReadAllLines(j.Log).Length==2,"Registro persistente con note su più righe");
                File.AppendAllText(j.Log,"???\r\n");
                Check(j.Recent(1)[0].Kind=="Avviso","Voce non leggibile segnalata senza perdere le precedenti");
                try { j.Scan(10,new CancellationToken(true),delegate{}); } catch(OperationCanceledException) { }
                Check(j.Recent(1)[0].Kind=="Annullamento" && j.History(3).Count==2,"Nessun rapporto parziale dopo l'annullamento");
                var demo = new Journal(Path.GetFullPath(Path.Combine("build","demo-" + Guid.NewGuid().ToString("N"))));
                r.Id=previous.Id;
                r.Seconds=30;
                r.Started="2026-01-02T10:15:00+01:00";
                r.Peak=99.7;
                r.Processes[0].Peak=81;
                r.Points.Clear();
                double[] series={98,96,98,97,96,90,81,98,99,99.7,96,97,93,92,95,98,97,94,99,97,96,95,92,69,93,98,99,97,99,98};
                r.InitialFree=15;
                for(int k=0;k<series.Length;k++)r.Points.Add(new Measurement { Seconds=k+1,Cpu=series[k],
                    Other=17.5+5*Math.Sin(k*Math.PI/5),FreeGiB=12+Math.Abs(Math.Cos(k*Math.PI/10))*3,
                    Disk=k==12?-1:10+6*Math.Cos(k*Math.PI/5) });
                r.Cpu=App.Round(series.Average());
                r.Processes[0].Mean+=r.Cpu-95;
                r.Child+=r.Cpu-95;
                r.Interpret();
                DemoCategories(r);
                demo.Save(r,null);
                demo.Add("Nota","Confronto con il carico durante il rendering.",r.Id);
                demo.Add("Intervento","Ridotto il numero di attività eseguite insieme.",r.Id);
                demo.Add("Verifica","Controllate le temperature durante la scansione.",r.Id);
                Snapshot(demo,"risultati",r);
                VerifyTemperatures(demo,r);
                VerifySensorSetup(demo);
                VerifyAutomatic(demo);
                VerifyControls(j);
                Console.WriteLine(count+" verifiche superate");
                return 0;
            }
            catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }
}
