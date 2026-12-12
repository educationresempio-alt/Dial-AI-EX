using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace ScopriEX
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
            Put(b,6,0,"Scopri-Rallentamento-EX",100000006,1000000);
            Put(b,7,0,"Battle.net",100000007,2000000);
            a.Disks["0 C:"] = new DiskSample {Time=100000000, Idle=0, Ops=0, Latency=0, Freq=10000000};
            b.Disks["0 C:"] = new DiskSample {Time=110000000, Idle=9000000, Ops=100, Latency=1000000, Freq=10000000};
            var r = new Report { Logical=4,Memory=32, Started="2026-01-02T10:00:00+01:00", CpuName="CPU di prova" };
            var analyzer = new Analyzer(r,6);
            analyzer.Add(a,b); analyzer.Finish();
            Check(r.Cpu==97.5 && r.Direct==5 && r.Child==72.5 && r.Diagnostic==2.5,"CPU e processi discendenti nati durante la scansione");
            Check(r.Other==17.5 && r.Unknown==0,"Altri processi e capacità complessiva");
            Check(r.Processes.Count(t=>t.Name=="blender")==2 && r.Processes[0].MaxCount==2,"Stesso nome con origini diverse e più istanze");
            Check(r.Processes.Single(t=>t.Name=="MsMpEng").Mean==10,"Riuso di un identificativo processo");
            Check(r.Disk==10 && r.Drives.Single().LatencyMs==1,"Attività e latenza disco");
            Check(r.Finding.Contains("CPU") && r.Actions[0].Contains("blender"),"Indicazione sulla concorrenza");
            b.Procs[1].Born=b.Time;
            Check(Analyzer.Group(b.Procs[3],b.Procs,6)==App.Other,"Esclusione di un genitore più recente del processo figlio");
            return r;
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
        static void Snapshot(Journal j,string name)
        {
            using (var win = new MainWindow(j))
            {
                win.FormBorderStyle=FormBorderStyle.None;
                win.ShowInTaskbar=false;
                win.StartPosition=FormStartPosition.Manual;
                win.Location=new Point(-30000,-30000);
                win.Opacity=0;
                win.Show();
                Application.DoEvents();
                using (var bmp = new Bitmap(win.ClientSize.Width,win.ClientSize.Height))
                {
                    win.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                    bmp.Save(Path.Combine("build",name + ".png"),System.Drawing.Imaging.ImageFormat.Png);
                }
                var controls = win.Controls.Cast<Control>().SelectMany(o=>o.Controls.Cast<Control>()).OfType<Button>().ToList();
                var log=controls.Single(o=>o.Text=="Registro");
                log.PerformClick(); Application.DoEvents();
                var hist=controls.Single(o=>o.Text=="Cronologia");
                hist.PerformClick(); Application.DoEvents();
                win.Close();
            }
            Check(true,"Rendering e navigazione · " + name);
        }
        [STAThread]
        public static int Main()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("it-IT");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                var j = new Journal(Path.GetFullPath(Path.Combine("build","test-" + Guid.NewGuid().ToString("N"))));
                Snapshot(j,"inizio");
                var r=Fixture();
                Timing();
                r.Info.Add("<script>alert('test')</script>");
                j.Save(r,null);
                string html=File.ReadAllText(j.HtmlPath(r));
                Check(html.Contains("&lt;script&gt;") && !html.Contains("<script>"),"Escape dei dati nel rapporto offline");
                var previous=j.History(1).Single();
                Check(previous.Id==r.Id && previous.Processes.Count==r.Processes.Count,"Salvataggio e rilettura JSON");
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
                r.Seconds=30;
                r.Started="2026-01-02T10:15:00+01:00";
                r.Peak=99.7;
                r.Processes[0].Peak=81;
                demo.Save(r,null);
                Snapshot(demo,"risultati");
                Console.WriteLine(count+" verifiche superate");
                return 0;
            }
            catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }
}
