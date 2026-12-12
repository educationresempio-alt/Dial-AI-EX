using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Security.Principal;
using System.Windows.Forms;

namespace DialEX
{
    internal sealed partial class MainWindow
    {
        static readonly Color[] Lines={UI.Accent,UI.Cyan,UI.Lilac};
        readonly ThermalLog thermalLog=new ThermalLog();
        readonly Timer clock=new Timer { Interval=600 };
        readonly Label[] tempTitle=new Label[3],tempValue=new Label[3],tempCaption=new Label[3];
        readonly Panel[] tempCards=new Panel[3];
        Label liveTitle, tempHint, noSensors;
        DialButton pause, clearHeat, guide;
        readonly PanelEx sensorBox=new PanelEx(true);
        DataGridView channels;
        Panel chart;
        TemperatureReport drawn;
        IDisposable watching;
        bool thermalOpened, stale;
        DateTime watchStarted;

        void MakeTemperatures()
        {
            Panel p=pages[3];
            liveTitle=LabelOn(p,"Temperature in tempo reale",12,Ink,true);
            pause=ButtonOn(p,"Pausa",ActionStyle.Primary,"pause",delegate { Safe(ToggleTemperatures); });
            clearHeat=ButtonOn(p,"Azzera",ActionStyle.Normal,null,delegate
            {
                thermalLog.Clear(); watchStarted=DateTime.UtcNow;
                ShowTemperatures(thermalLog.Snapshot());
            });
            tip.SetToolTip(clearHeat,"Azzera grafico e statistiche di questa scheda. I rapporti salvati restano disponibili.");
            guide=ButtonOn(p,"Guida sensori",ActionStyle.Normal,"help",delegate { Safe(SensorHelp); });
            for(int i=0;i<3;i++)
            {
                var card=tempCards[i]=new PanelEx(true);
                int part=i;
                card.Paint+=delegate(object sender,PaintEventArgs e)
                {
                    var g=e.Graphics;
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    UI.Box(g,new RectangleF(card.Width-S(55),S(16),S(38),S(38)),S(11),UI.Tint(UI.Surface,Lines[part],12));
                    UI.Glyph(g,new[]{"cpu","board","gpu"}[part],card.Width-S(47),S(24),S(22),Lines[part]);
                };
                p.Controls.Add(card);
                tempTitle[i]=LabelOn(card,Thermal.Parts[i].ToUpperInvariant(),9,Lines[i],true);
                tempValue[i]=LabelOn(card,"—",19,Ink,true);
                tempCaption[i]=LabelOn(card,"Ricerca dei sensori…",9,Muted);
            }
            chart=new PanelEx(true) {AccessibleName="Andamento delle temperature in gradi Celsius"};
            chart.Paint+=DrawTemperatures;
            FollowChart(chart);
            p.Controls.Add(chart);
            tempHint=LabelOn(p,"",9.5f,Muted);
            p.Controls.Add(sensorBox);
            channels=Grid(sensorBox,"Componente|16","Dispositivo e sensore|32","Attuale|12","Min|10","Media|10","Max|10","Fonte|20");
            foreach(int column in new[]{0,1,6})channels.Columns[column].DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            for(int i=2;i<=5;i++)channels.Columns[i].MinimumWidth=S(69);
            channels.CellFormatting+=delegate(object sender,DataGridViewCellFormattingEventArgs e)
            {
                if(e.RowIndex<0 || e.ColumnIndex!=6 || e.Value==null || channels.Columns[6].Width>=S(149))return;
                e.Value=e.Value.ToString().Replace("HardwareMonitor","Hardware\nMonitor");
                e.FormattingApplied=true;
            };
            channels.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            noSensors=LabelOn(sensorBox,"",10,Muted);
            noSensors.BackColor=UI.Surface;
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
            Place(liveTitle,0,0,width-403,38);
            Place(guide,width-387,0,156,38); Place(clearHeat,width-221,0,96,38); Place(pause,width-115,0,115,38);
            int size=(width-24)/3;
            for(int i=0;i<3;i++)
            {
                Place(tempCards[i],i*(size+12),50,size,100);
                Place(tempTitle[i],16,8,size-75,21); Place(tempValue[i],15,28,size-74,37);
                Place(tempCaption[i],15,65,size-28,28);
            }
            int h=Math.Max(85,Math.Min(242,Math.Min(height-356,height*31/100)));
            bool compact=width<920;
            channels.ColumnHeadersDefaultCellStyle.Padding=new Padding(S(compact?5:10),0,0,0);
            foreach(DataGridViewColumn column in channels.Columns)
            {
                column.DefaultCellStyle.Padding=compact?new Padding(S(4),S(4),S(1),S(4)):new Padding(S(10),S(7),S(4),S(7));
                column.DefaultCellStyle.Font=Face(compact?9:10);
            }
            Place(chart,0,161,width,h); Place(tempHint,0,163+h,width,34);
            int y=199+h;
            Place(sensorBox,0,y,width,height-y);
            Place(channels,10,10,width-20,height-y-20);
            Place(noSensors,10,10,width-20,height-y-20);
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
            pause.Symbol=paused ? "play" : "pause";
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
            channels.Visible=r.Sensors.Count>0;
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
            using(var grid=new Pen(UI.Edge))
            {
                if(highest==0)
                {
                    var text="Il grafico apparirà alla prima lettura disponibile.";
                    var span=g.MeasureString(text,Font);
                    g.DrawString(text,Font,txt,(w-span.Width)/2,(h-span.Height)/2);
                    return;
                }
                int left=S(56),right=w-S(27),top=S(h<S(130)?12:20),bottom=h-S(h<S(130)?24:32);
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
                if(points.Length>1) g.DrawString(end.ToLocalTime().ToString("HH:mm:ss"),tempCaption[0].Font,txt,right-S(53),bottom+S(3));
                // Use the time axis to select an observed sample, including gaps and missing values.
                var xs=points.Select(p=>left+(float)((DateTimeOffset.Parse(p.At)-begin).TotalSeconds/seconds)*(right-left)).ToArray();
                int focus=-1;
                if(heatPointer>=left && heatPointer<=right)
                {
                    focus=0;
                    for(int i=1;i<xs.Length;i++)
                        if(Math.Abs(heatPointer-xs[i])<Math.Abs(heatPointer-xs[focus]))focus=i;
                    Marker(g,xs[focus],top,bottom);
                }
                for(int i=0;i<3;i++)
                using(var pen=new Pen(Lines[i],2.2f*scale))
                using(var dot=new SolidBrush(Lines[i]))
                {
                    PointF? last=null;
                    DateTimeOffset prior=begin;
                    for(int index=0;index<points.Length;index++)
                    {
                        var p=points[index];
                        double? v=p.Value(i);
                        if(!v.HasValue) { last=null; continue; }
                        var stamp=DateTimeOffset.Parse(p.At);
                        float x=xs[index];
                        float y=bottom-(float)v.Value*(bottom-top)/max;
                        var pos=new PointF(x,y);
                        if(last.HasValue && (stamp-prior).TotalSeconds<12) g.DrawLine(pen,last.Value,pos);
                        float radius=(focus>=0?index==focus:p==points.Last()) ? 3.6f*scale : 1.6f*scale;
                        g.FillEllipse(dot,x-radius,y-radius,2*radius,2*radius);
                        last=pos; prior=stamp;
                    }
                }
                if(focus>=0)
                {
                    int boxW=S(196), x=xs[focus]>w/2?left+S(7):right-boxW-S(7);
                    int line=Math.Min(S(23),(h-S(14))/4),y=(h-4*line)/2;
                    var point=points[focus];
                    UI.Box(g,new RectangleF(x,y-S(3),boxW,line*4+S(6)),S(9),UI.Canvas,UI.Edge);
                    UI.Text(g,DateTimeOffset.Parse(point.At).ToLocalTime().ToString("HH:mm:ss"),Face(9,true),Ink,
                        new Rectangle(x+S(12),y,boxW-S(24),line));
                    for(int i=0;i<3;i++)
                    {
                        var bounds=new Rectangle(x+S(12),y+(i+1)*line,boxW-S(24),line);
                        UI.Text(g,Thermal.Parts[i],Face(9),Lines[i],bounds);
                        UI.Text(g,Thermal.Format(point.Value(i)),Face(9,true),Lines[i],bounds,ContentAlignment.MiddleRight);
                    }
                }
            }
        }

        void SensorHelp()
        {
            using(var help=new Form { Text="Guida sensori · "+App.Name, Font=Font, FormBorderStyle=FormBorderStyle.FixedDialog,
                MinimizeBox=false, MaximizeBox=false, ShowInTaskbar=false, StartPosition=FormStartPosition.CenterParent,
                ClientSize=new Size(S(680),S(486)), AutoScaleMode=AutoScaleMode.None, BackColor=UI.Canvas })
            {
                UI.Dark(help);
                bool admin;
                using(var user=WindowsIdentity.GetCurrent())
                    admin=new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
                bool driver;
                using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO"))
                    driver=key!=null;
                var heading=LabelOn(help,"Come leggere le temperature",16,Ink,true);
                Place(heading,23,14,635,38);
                var state=LabelOn(help,(admin ? "Sessione amministratore" : "Sessione standard")+
                    "   ·   PawnIO "+(driver ? "rilevato" : "non rilevato"),10,UI.Accent,true);
                Place(state,24,55,630,28);
                var details=LabelOn(help,
                    "Dial EX usa LibreHardwareMonitor e le fonti Windows disponibili. Le schede mostrano il sensore principale più caldo fra quelli della stessa priorità. Il grafico segue le schede. La tabella distingue core, punto caldo, chipset e altri sensori.\r\n\r\n"+
                    "«n.d.» indica una lettura mancante. Alcuni produttori non espongono i sensori o li identificano solo con un numero. Una zona termica generica non viene attribuita a CPU, scheda madre o GPU.\r\n\r\n"+
                    "Per alcuni sensori CPU e scheda madre possono servire il driver ufficiale firmato PawnIO e privilegi di amministratore. Verifica prima le regole del tuo PC. Dial EX non installa driver. Dopo aver configurato il supporto, riapri Dial EX e ripeti la prova.\r\n\r\n"+
                    "Se già in uso, Dial EX può leggere anche i sensori WMI di LibreHardwareMonitor e OpenHardwareMonitor. Le letture dipendono da hardware, firmware e driver.",10,Ink);
                Place(details,24,88,632,303);
                var site=ButtonOn(help,"Sito ufficiale PawnIO",ActionStyle.Primary,null,delegate
                {
                    Safe(delegate { using(Process.Start(new ProcessStartInfo("https://pawnio.eu/"){UseShellExecute=true})){} });
                });
                Place(site,24,417,204,44);
                var notices=ButtonOn(help,"Licenze e sorgenti",ActionStyle.Normal,null,delegate
                {
                    using(var f=new Form { Text="Licenze e sorgenti",StartPosition=FormStartPosition.CenterParent,
                        ClientSize=new Size(S(660),S(450)) })
                    {
                        UI.Dark(f);
                        f.Controls.Add(new TextBox { Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,
                            BackColor=UI.Surface,ForeColor=Ink,Font=Font,Text=SensorResources.Notices().Replace("\r\n","\n").Replace("\n","\r\n") });
                        f.ShowDialog(help);
                    }
                });
                Place(notices,239,417,190,44);
                var done=ButtonOn(help,"Chiudi",ActionStyle.Normal,null,delegate { help.Close(); });
                Place(done,527,417,129,44);
                help.CancelButton=done;
                help.ShowDialog(this);
            }
        }
    }
}
