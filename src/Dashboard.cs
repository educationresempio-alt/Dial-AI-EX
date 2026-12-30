using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace DialEX
{
    internal sealed partial class MainWindow
    {
        void PaintNav(object sender,PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            int w=nav.Width,h=nav.Height;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var p=new Pen(UI.Edge))
            {
                g.DrawLine(p,w-1,0,w-1,h);
                g.DrawLine(p,S(16),h-S(70),w-S(16),h-S(70));
            }
            UI.Glyph(g,"dial",S(17),S(29),S(35),UI.Accent);
            if(narrow) {UI.Glyph(g,"lock",S(24),h-S(46),S(20),Muted);return;}
            var brand=new Rectangle(S(55),S(19),S(88),S(50));
            const TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine;
            float size=19;
            while(size>14 && TextRenderer.MeasureText(g,"Dial AI",Face(size,true,true),Size.Empty,flags).Width>brand.Width-S(2))size-=.5f;
            UI.Text(g,"Dial AI",Face(size,true,true),Ink,brand);
            UI.Box(g,new RectangleF(S(145),S(30),S(31),S(21)),S(6),UI.Accent);
            UI.Text(g,"EX",Face(10,true),UI.Canvas,new Rectangle(S(145),S(29),S(31),S(22)),ContentAlignment.MiddleCenter);
            UI.Text(g,"MONITORAGGIO",Face(8.5f,true),UI.Dim,new Rectangle(S(24),S(87),w-S(32),S(30)));
            UI.Glyph(g,"lock",S(23),h-S(49),S(19),Muted);
            UI.Text(g,"Dati locali",Face(10,true),Ink,new Rectangle(S(54),h-S(58),S(121),S(24)));
            UI.Text(g,"Versione "+App.Version,Face(9),Muted,new Rectangle(S(54),h-S(35),S(121),S(21)));
        }
        void PaintStep(Graphics g,int i)
        {
            var c=steps[i];
            var color=new[]{UI.Accent,UI.Cyan,UI.Lilac}[i];
            var symbol=new[]{"pulse","temp","notes"}[i];
            var name=new[]{"Analizza il carico","Controlla il calore","Tieni un registro"}[i];
            var desc=new[]{"Confronta CPU, memoria e disco. Controlla l’origine dei processi.",
                "Segui le temperature di CPU, scheda madre e GPU in tempo reale.",
                "Annota le modifiche e confronta i risultati nella cronologia."}[i];
            int x=S(18),y=c.Height<S(165)?S(13):S(22);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            UI.Box(g,new RectangleF(x,y,S(35),S(35)),S(10),UI.Tint(UI.Surface,color,12));
            UI.Glyph(g,symbol,x+S(7),y+S(7),S(21),color);
            UI.Text(g,name,Face(12,true),Ink,new Rectangle(x,y+S(41),c.Width-2*x,S(27)));
            TextRenderer.DrawText(g,desc,Face(c.Width<S(265)?9:10),new Rectangle(x,y+S(73),c.Width-2*x,c.Height-y-S(76)),
                Muted,TextFormatFlags.WordBreak|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis);
        }
        void PaintIntro(object sender,PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int w=intro.Width,h=intro.Height;
            float x=w*.766f,y=h*.515f,r=Math.Min(w*.165f,h*.365f);
            int pad=w<S(800)?S(26):S(40);
            UI.Glyph(g,"pulse",pad,h/2-S(96),S(19),UI.Accent);
            UI.Text(g,stop==null?"PRIMA SCANSIONE":"ANALISI IN CORSO",Face(9,true),UI.Accent,
                new Rectangle(pad+S(26),h/2-S(101),S(220),S(29)));
            var inner=g.Save();
            g.SetClip(new Rectangle(2,2,w-4,h-4),CombineMode.Intersect);
            using(var glow=new GraphicsPath())
            {
                glow.AddEllipse(x-1.42f*r,y-1.42f*r,r*2.84f,r*2.84f);
                using(var brush=new PathGradientBrush(glow))
                {
                    brush.CenterColor=UI.Tint(UI.Surface,UI.Accent,10);
                    brush.SurroundColors=new[]{UI.Surface};
                    g.FillPath(brush,glow);
                }
            }
            g.Restore(inner);
            double amount=stop==null?.735:App.Bound(percent)/100;
            const int begin=143,sweep=254;
            using(var pen=new Pen(UI.Edge))
            {
                foreach(float mult in new[]{.72f,1.08f,1.21f})
                {
                    float d=r*mult;
                    g.DrawArc(pen,x-d,y-d,d*2,d*2,begin-8,sweep+16);
                }
                for(int j=0;j<=60;j++)
                {
                    double a=begin+j*sweep/60d;
                    bool lit=j/60d<=amount;
                    pen.Color=lit?UI.Tint(UI.Accent,UI.Cyan,Math.Max(0,51-j)):UI.Tint(UI.Edge,Muted,31);
                    pen.Width=r*(j%5==0?.021f:.011f);
                    g.DrawLine(pen,UI.Polar(x,y,r*(j%5==0?.845f:.929f),a),UI.Polar(x,y,r,a));
                }
                pen.Width=r*.049f;pen.StartCap=pen.EndCap=LineCap.Round;
                pen.Color=UI.Edge;
                g.DrawArc(pen,x-r*.773f,y-r*.773f,r*1.546f,r*1.546f,begin,sweep);
                pen.Color=UI.Accent;
                if(amount>0)g.DrawArc(pen,x-r*.773f,y-r*.773f,r*1.546f,r*1.546f,begin,(float)(sweep*amount));
            }
            double angle=begin+sweep*amount;
            using(var needle=new SolidBrush(UI.Accent))
            {
                g.FillPolygon(needle,new[]{UI.Polar(x,y,r*.074f,angle-90),UI.Polar(x,y,r*.682f,angle),
                    UI.Polar(x,y,r*.074f,angle+90),UI.Polar(x,y,r*.14f,angle+180)});
                g.FillEllipse(needle,x-r*.091f,y-r*.091f,r*.182f,r*.182f);
                needle.Color=UI.Canvas;g.FillEllipse(needle,x-r*.045f,y-r*.045f,r*.09f,r*.09f);
            }
            UI.Text(g,stop==null?App.Name:percent+"%",Face(16,true,stop==null),Ink,
                new Rectangle((int)(x-r),(int)(y+r*.34f),(int)(r*2),S(35)),ContentAlignment.MiddleCenter);
        }
        void PaintMetric(Graphics g,PanelEx card,int i)
        {
            if(current==null)return;
            var m=current;
            string[] names={"CPU media","CPU senza agenti","RAM disponibile","Attività disco"};
            string[] hints={"Picco  "+App.Pc(m.Peak),"Senza agenti e Dial AI EX","Minimo su "+App.Gb(m.Memory),"Disco più occupato"};
            string[] icons={"cpu","apps","ram","disk"};
            Color color=MetricColors[i];
            double v=new[]{m.Cpu,m.Other,m.Memory>0 && m.Free>=0?100*m.Free/m.Memory:-1,m.Disk}[i];
            string value=i==2?App.Gb(m.Free):App.Pc(v);
            int w=card.Width,h=card.Height,left=w<S(210)?S(12):S(17);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int top=h<S(105)?S(9):S(14);
            UI.Glyph(g,icons[i],left,top,S(19),color);
            UI.Text(g,names[i],Face(w<S(201)?9:10,true),Muted,new Rectangle(left+S(25),top-S(3),w-left-S(33),S(24)));
            UI.Text(g,value,Face(w<S(198)?17:21,true),Ink,new Rectangle(left,h/2-S(20),w-left-S(8),S(43)));
            UI.Text(g,hints[i],Face(w<S(189)?8.5f:9),UI.Dim,new Rectangle(left,h-top-S(19),w-left-S(5),S(19)));
            int d=S(w<S(192)?30:w<S(221)?40:50);
            if(v<0 || TextRenderer.MeasureText(g,value,Face(w<S(198)?17:21,true)).Width+left+d+S(20)>w)return;
            using(var p=new Pen(UI.Edge,S(w<S(192)?4:5)) {StartCap=LineCap.Round,EndCap=LineCap.Round})
            {
                var rect=new Rectangle(w-d-S(17),(h-d)/2+S(4),d,d);
                g.DrawArc(p,rect,140,260);
                p.Color=color;
                if(v>0) g.DrawArc(p,rect,140,(float)(2.6*App.Bound(v)));
            }
        }
        void PaintDiagnosis(object sender,PaintEventArgs e)
        {
            if(current==null)return;
            bool issue=current.Cpu>=85 || current.Disk>=85 || current.Commit>=90 || current.Warnings.Count>0 ||
                (current.Free>=0 && current.Memory>0 && current.Free/current.Memory<.1);
            UI.Glyph(e.Graphics,issue?"alert":"info",S(17),resultTitle.Top+S(3),S(23),issue?Amber:UI.Cyan);
        }
        int cpuPointer=-1,heatPointer=-1;
        void FollowChart(Control target)
        {
            target.MouseMove+=delegate(object sender,MouseEventArgs e)
            {
                if(target==analysisChart)cpuPointer=e.X;else heatPointer=e.X;
                target.Invalidate();
            };
            target.MouseLeave+=delegate
            {
                if(target==analysisChart)cpuPointer=-1;else heatPointer=-1;
                target.Invalidate();
            };
        }
        void Marker(Graphics g,float x,int top,int bottom)
        {
            using(var line=new Pen(UI.Dim) { DashStyle=DashStyle.Dash })
                g.DrawLine(line,x,top,x,bottom);
        }
        static readonly string[] MetricNames={"Utilizzo CPU","CPU senza agenti","RAM disponibile","Disco più attivo"};
        static readonly Color[] MetricColors={UI.Accent,UI.Cyan,UI.Lilac,UI.Amber};
        int metric;
        internal void SelectMetric(int index)
        {
            metric=index;
            cpuPointer=-1;
            for(int i=0;i<cards.Length;i++)
            {
                cards[i].Stroke=i==metric?UI.Tint(UI.Edge,MetricColors[i],72):UI.Edge;
                cards[i].AccessibleDescription=(i==metric?"Grafico selezionato. ":"")+"Alt+"+(i+1);
                cards[i].Invalidate();
            }
            analysisChart.AccessibleName="Grafico · "+MetricNames[metric];
            tip.SetToolTip(analysisChart,metric==3?"Per ogni intervallo è riportato il disco più attivo. Il disco può cambiare.":
                "Seleziona un quadrante per cambiare grafico. Sposta il puntatore per leggere una misura.");
            analysisChart.Invalidate();
        }

        void DrawMetric(object sender,PaintEventArgs e)
        {
            if(current==null)return;
            Graphics g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int w=analysisChart.Width,h=analysisChart.Height;
            var color=MetricColors[metric];
            bool ram=metric==2;
            int left=S(ram?77:55),top=S(53),right=w-S(22),bottom=h-S(30);
            UI.Text(g,MetricNames[metric],Face(12,true),Ink,new Rectangle(S(18),S(8),w-S(190),S(30)));
            if(right<=left || bottom<=top)return;

            var samples=current.Points.ToList();
            if(ram && current.InitialFree>=0)samples.Insert(0,new Measurement {Seconds=0,FreeGiB=current.InitialFree});
            var values=samples.Select(t=>metric==0?t.Cpu:metric==1?t.Other:ram?t.FreeGiB:t.Disk).ToArray();
            if(!values.Any(v=>v>=0))
            {
                UI.Text(g,"Nessun campione disponibile per questa misura.",Face(10),Muted,
                    new Rectangle(S(12),S(36),w-S(24),h-S(45)),ContentAlignment.MiddleCenter);
                return;
            }
            Func<double,string> format=ram ? (Func<double,string>)App.Gb : App.Pc;
            double max=ram ? Math.Max(1,Math.Max(current.Memory,values.Max())):100;
            using(var pen=new Pen(UI.Edge))
            {
                for(int i=0;i<3;i++)
                {
                    int y=top+i*(bottom-top)/2;
                    g.DrawLine(pen,left,y,right,y);
                    UI.Text(g,format(max*(2-i)/2),Face(8.5f),Muted,new Rectangle(0,y-S(10),left-S(10),S(20)),ContentAlignment.MiddleRight);
                }
            }
            double seconds=Math.Max(1,Math.Max(current.Seconds,samples.Last().Seconds));
            for(int i=0;i<=4;i++)
            {
                int x=left+(right-left)*i/4;
                UI.Text(g,(seconds*i/4).ToString("0.#")+" s",Face(8.5f),Muted,
                    new Rectangle(x-S(30),bottom+S(3),S(60),S(21)),ContentAlignment.MiddleCenter);
            }
            var points=samples.Select((t,i)=>new PointF(left+(float)(t.Seconds/seconds*(right-left)),
                bottom-(float)(App.Bound(values[i]*100/max)*(bottom-top)/100))).ToArray();
            int focus=-1;
            string label=ram?"Minimo   "+format(values.Where(v=>v>=0).Min()):"Picco   "+format(values.Max());
            if(cpuPointer>=left && cpuPointer<=right)
            {
                focus=0;
                for(int i=1;i<points.Length;i++)
                    if(Math.Abs(cpuPointer-points[i].X)<Math.Abs(cpuPointer-points[focus].X))focus=i;
                label=samples[focus].Seconds.ToString("0.#")+" s   ·   "+format(values[focus]);
                Marker(g,points[focus].X,top,bottom);
            }
            UI.Text(g,label,Face(9.5f,true),color,new Rectangle(w-S(188),S(8),S(168),S(30)),ContentAlignment.MiddleRight);

            // Never join missing observations or plot them as zero.
            using(var brush=new LinearGradientBrush(new Rectangle(left,top,right-left,bottom-top),
                Color.FromArgb(78,color),Color.FromArgb(2,color),LinearGradientMode.Vertical))
            using(var pen=new Pen(color,2.4f*scale){LineJoin=LineJoin.Round})
            using(var dot=new SolidBrush(color))
            {
                int first=0;
                for(int i=0;i<=points.Length;i++)
                {
                    if(i<points.Length && values[i]>=0)continue;
                    if(i-first>=2)
                    {
                        var line=new PointF[i-first];
                        Array.Copy(points,first,line,0,line.Length);
                        using(var path=new GraphicsPath())
                        {
                            path.AddLines(line);path.AddLine(line.Last().X,bottom,line.First().X,bottom);path.CloseFigure();
                            g.FillPath(brush,path);g.DrawLines(pen,line);
                        }
                    }
                    if(i>first && (focus<0 || i-first==1))
                    {
                        PointF last=points[i-1];
                        g.FillEllipse(dot,last.X-S(3),last.Y-S(3),S(6),S(6));
                    }
                    first=i+1;
                }
                if(focus>=0 && values[focus]>=0)g.FillEllipse(dot,points[focus].X-S(3),points[focus].Y-S(3),S(6),S(6));
            }
        }
        void PaintCell(object sender,DataGridViewCellPaintingEventArgs e)
        {
            if(e.RowIndex<0 || e.ColumnIndex<0)return;
            var grid=(DataGridView)sender;
            var r=e.CellBounds;
            string value=Convert.ToString(e.FormattedValue);
            bool badge=(grid==processes || grid==logGrid) && e.ColumnIndex==1;
            bool usage=(grid==processes && e.ColumnIndex==3) || (grid==history && e.ColumnIndex==2);
            bool publisher=grid==processes && e.ColumnIndex==2;
            if(!badge && !usage && !publisher)return;
            e.PaintBackground(e.ClipBounds,true);
            var g=e.Graphics;var state=g.Save();
            g.SetClip(Rectangle.Intersect(r,e.ClipBounds),CombineMode.Intersect);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int x=r.X+S(11),y=r.Y+r.Height/2;
            if(publisher)
            {
                UI.Text(g,value,Face(r.Width<S(148)?9:9.5f),Ink,new Rectangle(r.X+S(6),r.Y,r.Width-S(10),r.Height));
            }
            else if(badge)
            {
                Color color=grid==logGrid ? (value=="Intervento"?UI.Accent:value=="Nota"?UI.Lilac:UI.Cyan) :
                    CategoryColor(value);
                Font font=Face(r.Width<S(163)?8.5f:9,true);
                int tag=Math.Min(r.Width-S(14),TextRenderer.MeasureText(g,value,font,new Size(1000,S(26)),TextFormatFlags.NoPadding).Width+S(18));
                UI.Box(g,new RectangleF(x,y-S(12),tag,S(24)),S(7),UI.Tint(UI.Surface,color,11));
                UI.Text(g,value,font,color,new Rectangle(x,y-S(13),tag,S(25)),ContentAlignment.MiddleCenter);
            }
            else
            {
                double pc;
                if(r.Width>S(110) && double.TryParse(value.TrimEnd('%'),out pc))
                {
                    float width=r.Width-S(92);
                    UI.Box(g,new RectangleF(x,y-S(3),width,S(6)),S(3),UI.Edge);
                    UI.Box(g,new RectangleF(x,y-S(3),width*(float)(App.Bound(pc)/100),S(6)),S(3),pc>=85?Amber:UI.Accent);
                    x+=r.Width-S(79);
                }
                UI.Text(g,value,Face(10,true),Ink,new Rectangle(x,r.Y,Math.Max(0,r.Right-x),r.Height));
            }
            g.Restore(state); e.Handled=true;
        }
    }
}
