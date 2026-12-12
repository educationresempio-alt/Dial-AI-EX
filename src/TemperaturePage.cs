using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Security.Principal;
using System.Windows.Forms;

namespace ScopriEX
{
    internal sealed partial class MainWindow
    {
        static readonly Color[] Lines={ Jade, Color.FromArgb(49,101,181), Color.FromArgb(181,83,18) };
        readonly ThermalLog thermalLog=new ThermalLog();
        readonly Timer clock=new Timer { Interval=600 };
        readonly Label[] tempTitle=new Label[3],tempValue=new Label[3],tempCaption=new Label[3];
        readonly Panel[] tempCards=new Panel[3];
        Label liveTitle, tempHint, noSensors;
        Button pause, clearHeat, guide;
        DataGridView channels;
        Panel chart;
        TemperatureReport drawn;
        IDisposable watching;
        bool thermalOpened, stale;
        DateTime watchStarted;

        sealed class ChartBox : Panel { internal ChartBox() { DoubleBuffered=true; ResizeRedraw=true; } }
        void MakeTemperatures()
        {
            Panel p=pages[3];
            liveTitle=LabelOn(p,"Temperature in tempo reale",12,Ink,true);
            pause=ButtonOn(p,"Pausa",Jade,White,delegate { Safe(ToggleTemperatures); });
            clearHeat=ButtonOn(p,"Azzera",White,Ink,delegate
            {
                thermalLog.Clear(); watchStarted=DateTime.UtcNow;
                ShowTemperatures(thermalLog.Snapshot());
            });
            tip.SetToolTip(clearHeat,"Azzera grafico e statistiche di questa scheda. I rapporti salvati restano disponibili.");
            guide=ButtonOn(p,"Guida sensori",White,Jade,delegate { Safe(SensorHelp); });
            for(int i=0;i<3;i++)
            {
                var card=tempCards[i]=new Panel {BackColor=White};
                p.Controls.Add(card);
                tempTitle[i]=LabelOn(card,Thermal.Parts[i].ToUpperInvariant(),9,Lines[i],true);
                tempValue[i]=LabelOn(card,"—",19,Ink,true);
                tempCaption[i]=LabelOn(card,"Ricerca dei sensori…",9,Muted);
            }
            chart=new ChartBox {BackColor=White,AccessibleName="Andamento delle temperature in gradi Celsius"};
            chart.Paint+=DrawTemperatures;
            p.Controls.Add(chart);
            tempHint=LabelOn(p,"",9.5f,Muted);
            channels=Grid(p,"Componente|16","Dispositivo e sensore|32","Attuale|12","Min|10","Media|10","Max|10","Fonte|20");
            channels.Columns[1].DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            channels.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            noSensors=LabelOn(p,"",10,Muted);
            noSensors.BackColor=White;
            noSensors.TextAlign=ContentAlignment.MiddleCenter;
            noSensors.BringToFront();
            clock.Tick+=delegate
            {
                if(selected!=3 || watching==null) return;
                var r=thermalLog.Snapshot();
                bool old=IsOld(r);
                if(drawn==null || r.At!=drawn.At || stale!=old) ShowTemperatures(r);
            };
        }
        void LayoutTemperatures(int width,int height)
        {
            Place(liveTitle,0,0,width-385,38);
            Place(guide,width-370,0,139,38); Place(clearHeat,width-221,0,96,38); Place(pause,width-115,0,115,38);
            int size=(width-24)/3;
            for(int i=0;i<3;i++)
            {
                Place(tempCards[i],i*(size+12),50,size,100);
                Place(tempTitle[i],15,8,size-28,21); Place(tempValue[i],14,28,size-25,37);
                Place(tempCaption[i],15,65,size-28,28);
            }
            int h=Math.Max(81,Math.Min(190,height-319));
            Place(chart,0,161,width,h); Place(tempHint,0,163+h,width,34);
            int y=199+h;
            Place(channels,0,y,width,height-y);
            Place(noSensors,0,y,width,height-y);
        }

        void OpenTemperatures()
        {
            if(!thermalOpened) { thermalOpened=true; ToggleTemperatures(); }
            else ShowTemperatures(thermalLog.Snapshot());
        }
#if EX_TESTS
        internal void PreviewTemperatures(TemperatureReport r)
        {
            thermalOpened=true;
            SelectPage(3);
            ShowTemperatures(r);
        }
#endif
        void ToggleTemperatures()
        {
            if(watching==null)
            {
                watching=ThermalFeed.Watch(thermalLog);
                watchStarted=DateTime.UtcNow;
                clock.Start();
            }
            else { clock.Stop(); watching.Dispose(); watching=null; }
            ShowTemperatures(thermalLog.Snapshot());
        }
        void CloseTemperatures()
        {
            clock.Stop(); clock.Dispose();
            if(watching!=null) { watching.Dispose(); watching=null; }
        }
        bool IsOld(TemperatureReport r)
        {
            DateTimeOffset at;
            if(watching==null) return false;
            if(!DateTimeOffset.TryParse(r.At,out at)) return (DateTime.UtcNow-watchStarted).TotalSeconds>12;
            return (DateTime.UtcNow-at.UtcDateTime).TotalSeconds>12 || at.UtcDateTime<watchStarted;
        }

        internal void ShowTemperatures(TemperatureReport r)
        {
            stale=IsOld(r);
            drawn=r;
            bool paused=watching==null;
            bool waiting=r.Frames==0 && !paused && !stale;
            pause.Text=paused ? "Riprendi" : "Pausa";
            string time=r.At==null ? "" : "   ·   "+DateTimeOffset.Parse(r.At).ToLocalTime().ToString("HH:mm:ss");
            liveTitle.Text=(paused ? "In pausa" : stale ? "In attesa di nuovi dati" : "Temperature in tempo reale")+time;
            for(int i=0;i<3;i++)
            {
                var row=stale ? null : r.Primary(Thermal.Parts[i]);
                tempValue[i].Text=waiting ? "—" : row==null ? "n.d." : Thermal.Format(row.Current);
                tempValue[i].ForeColor=row==null ? Muted : Lines[i];
                tempCaption[i].Text=waiting ? "Ricerca dei sensori…" : row==null ? "Nessuna lettura disponibile" :
                    row.Sensor+"   ·   Max "+Thermal.Format(row.Max);
                tip.SetToolTip(tempCaption[i],row==null ? "Consulta la guida sensori." : row.Device+" · "+row.Sensor+" · "+row.Source);
            }
            bool missing=Enumerable.Range(0,3).Any(i=>!r.Value(i).HasValue);
            tempHint.Text=waiting ? "Lettura dei sensori del computer…" : stale ? "Dati in ritardo. Il grafico conserva le misure precedenti." :
                missing ? "Mancano alcune letture. Apri «Guida sensori» per verificare compatibilità e permessi." :
                "Valori in °C per sensore   ·   "+r.Frames+" letture   ·   Grafico delle ultime 60 letture";
            if(r.Notes.Count>0) tip.SetToolTip(tempHint,string.Join("\n",r.Notes));
            else tip.SetToolTip(tempHint,tempHint.Text);
            noSensors.Visible=r.Sensors.Count==0;
            channels.Visible=!noSensors.Visible;
            noSensors.Text=waiting ? "Rilevamento in corso…" : "Nessun sensore accessibile. Consulta la guida nella parte superiore della scheda.";
            if(channels.Rows.Count!=r.Sensors.Count) channels.Rows.Clear();
            for(int i=0;i<r.Sensors.Count;i++)
            {
                var s=r.Sensors[i];
                if(i==channels.Rows.Count) channels.Rows.Add();
                var row=channels.Rows[i];
                string[] cells={s.Part,s.Device+" · "+s.Sensor,stale ? "n.d." : Thermal.Format(s.Current),
                    Thermal.Format(s.Min),Thermal.Format(s.Mean),Thermal.Format(s.Max),s.Source};
                for(int c=0;c<cells.Length;c++) if(!object.Equals(row.Cells[c].Value,cells[c])) row.Cells[c].Value=cells[c];
                row.Cells[2].Style.ForeColor=Lines[Array.IndexOf(Thermal.Parts,s.Part)];
                row.Cells[1].ToolTipText=s.Device+" · "+s.Sensor+" · "+s.Count+" valori";
            }
            if(stop==null && selected==3)
                status.Text=paused ? "Monitoraggio in pausa. Le scansioni raccolgono le proprie misure." :
                    "Aggiornamento ogni 2 s circa anche nelle altre schede. Solo le scansioni salvano i dati nel rapporto.";
            chart.Invalidate();
        }

        void DrawTemperatures(object sender,PaintEventArgs e)
        {
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int w=chart.ClientSize.Width,h=chart.ClientSize.Height;
            if (w<=S(80) || h<=S(40)) return;
            var points=drawn==null ? new TemperaturePoint[0] : drawn.Trend.ToArray();
            double highest=points.SelectMany(p=>new[]{p.Cpu,p.Board,p.Gpu}).Where(v=>v.HasValue).Select(v=>v.Value).DefaultIfEmpty(0).Max();
            using(var txt=new SolidBrush(Muted))
            using(var grid=new Pen(Edge))
            {
                if(highest==0)
                {
                    var text="Il grafico apparirà alla prima lettura disponibile.";
                    var span=g.MeasureString(text,Font);
                    g.DrawString(text,Font,txt,(w-span.Width)/2,(h-span.Height)/2);
                    return;
                }
                int left=S(56),right=w-S(27),top=S(15),bottom=h-S(25);
                int max=(int)Math.Max(100,Math.Ceiling(highest/20)*20);
                int n=h<S(125) ? 2 : 4;
                for(int i=0;i<=n;i++)
                {
                    int y=bottom-i*(bottom-top)/n;
                    g.DrawLine(grid,left,y,right,y);
                    g.DrawString((max*i/n)+"°",tempTitle[0].Font,txt,S(12),y-S(9));
                }
                DateTimeOffset begin=DateTimeOffset.Parse(points[0].At);
                DateTimeOffset end=DateTimeOffset.Parse(points.Last().At);
                double seconds=Math.Max(1,(end-begin).TotalSeconds);
                g.DrawString(begin.ToLocalTime().ToString("HH:mm:ss"),tempCaption[0].Font,txt,left,bottom+S(3));
                if(points.Length>1) g.DrawString(end.ToLocalTime().ToString("HH:mm:ss"),tempCaption[0].Font,txt,right-S(48),bottom+S(3));
                for(int i=0;i<3;i++)
                using(var pen=new Pen(Lines[i],2.2f*scale))
                using(var dot=new SolidBrush(Lines[i]))
                {
                    PointF? last=null;
                    DateTimeOffset prior=begin;
                    foreach(var p in points)
                    {
                        double? v=p.Value(i);
                        if(!v.HasValue) { last=null; continue; }
                        var stamp=DateTimeOffset.Parse(p.At);
                        float x=left+(float)((stamp-begin).TotalSeconds/seconds)*(right-left);
                        float y=bottom-(float)v.Value*(bottom-top)/max;
                        var pos=new PointF(x,y);
                        if(last.HasValue && (stamp-prior).TotalSeconds<12) g.DrawLine(pen,last.Value,pos);
                        float radius=p==points.Last() ? 3.6f*scale : 1.6f*scale;
                        g.FillEllipse(dot,x-radius,y-radius,2*radius,2*radius);
                        last=pos; prior=stamp;
                    }
                }
            }
        }

        void SensorHelp()
        {
            using(var help=new Form { Text="Guida sensori · "+App.Name, Font=Font, FormBorderStyle=FormBorderStyle.FixedDialog,
                MinimizeBox=false, MaximizeBox=false, ShowInTaskbar=false, StartPosition=FormStartPosition.CenterParent,
                ClientSize=new Size(S(680),S(486)), AutoScaleMode=AutoScaleMode.None, BackColor=White })
            {
                bool admin;
                using(var user=WindowsIdentity.GetCurrent())
                    admin=new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
                bool driver;
                using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO"))
                    driver=key!=null;
                var heading=LabelOn(help,"Come leggere le temperature",16,Ink,true);
                Place(heading,23,14,635,38);
                var state=LabelOn(help,(admin ? "Sessione amministratore" : "Sessione standard")+
                    "   ·   PawnIO "+(driver ? "rilevato" : "non rilevato"),10,Jade,true);
                Place(state,24,55,630,28);
                var details=LabelOn(help,
                    "EX usa LibreHardwareMonitor e le fonti Windows disponibili. Le schede mostrano il sensore principale più caldo fra quelli della stessa priorità. Il grafico segue le schede. La tabella distingue core, punto caldo, chipset e altri sensori.\r\n\r\n"+
                    "«n.d.» indica una lettura mancante. Alcuni produttori non espongono i sensori o li identificano solo con un numero. Una zona termica generica non viene attribuita a CPU, scheda madre o GPU.\r\n\r\n"+
                    "Per alcuni sensori CPU e scheda madre possono servire il driver ufficiale firmato PawnIO e privilegi di amministratore. Verifica prima le regole del tuo PC. EX non installa driver. Dopo aver configurato il supporto, riapri EX e ripeti la prova.\r\n\r\n"+
                    "Se già in uso, EX può leggere anche i sensori WMI di LibreHardwareMonitor e OpenHardwareMonitor. Le letture dipendono da hardware, firmware e driver.",10,Ink);
                Place(details,24,88,632,303);
                var site=ButtonOn(help,"Sito ufficiale PawnIO",Jade,White,delegate
                {
                    Safe(delegate { using(Process.Start(new ProcessStartInfo("https://pawnio.eu/"){UseShellExecute=true})){} });
                });
                Place(site,24,417,204,44);
                var notices=ButtonOn(help,"Licenze e sorgenti",Mist,Ink,delegate
                {
                    using(var f=new Form { Text="Licenze e sorgenti",StartPosition=FormStartPosition.CenterParent,
                        ClientSize=new Size(S(660),S(450)) })
                    {
                        f.Controls.Add(new TextBox { Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,
                            BackColor=White,Font=Font,Text=SensorResources.Notices().Replace("\r\n","\n").Replace("\n","\r\n") });
                        f.ShowDialog(help);
                    }
                });
                Place(notices,239,417,190,44);
                var done=ButtonOn(help,"Chiudi",Mist,Ink,delegate { help.Close(); });
                Place(done,527,417,129,44);
                help.CancelButton=done;
                help.ShowDialog(this);
            }
        }
    }
}
