using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DialEX
{
    internal static class UI
    {
        internal static readonly Color Canvas = C(0x101215), Rail = C(0x16191D), Surface = C(0x1B1F24),
            Edge = C(0x30363C), Raised = C(0x252A31), Ink = C(0xF5F6F7), Muted = C(0xA7AFBA),
            Dim = C(0x919BA8), Accent = C(0xBEF568), Cyan = C(0x70D6EB), Lilac = C(0xBAA4FF),
            Amber = C(0xFFBC72), Red = C(0xFF8F85), Active = C(0x2A3526), Row = C(0x26342D);
        static Color C(int rgb) { return Color.FromArgb(255,Color.FromArgb(rgb)); }
        internal static Color Tint(Color bg,Color fg,int pct)
        {
            return Color.FromArgb((bg.R*(100-pct)+fg.R*pct)/100,(bg.G*(100-pct)+fg.G*pct)/100,(bg.B*(100-pct)+fg.B*pct)/100);
        }

        // ButtonBase can skip background painting. Cover the whole buffer, including
        // the rounded corners, before drawing any transparent or antialiased pixels.
        internal static void PaintSurface(Control control,Graphics g)
        {
            var parent=control.Parent;
            var panel=parent as PanelEx;
            Color color=panel!=null && panel.Card ? panel.Fill : parent==null ? UI.Canvas : parent.BackColor;
            using(var brush=new SolidBrush(color.A==255 ? color : UI.Canvas))
                g.FillRectangle(brush,control.ClientRectangle);
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
        [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd,string app,string sub);
        internal static void Dark(Form form)
        {
            form.HandleCreated+=delegate { DarkTitle(form); };
            if(form.IsHandleCreated) DarkTitle(form);
        }
        static void DarkTitle(Form form)
        {
            int yes=1;
            try { if(DwmSetWindowAttribute(form.Handle,20,ref yes,4)!=0) DwmSetWindowAttribute(form.Handle,19,ref yes,4); }
            catch(EntryPointNotFoundException) { }
        }
        internal static void Scroll(Control control)
        {
            control.HandleCreated+=delegate { SetWindowTheme(control.Handle,"DarkMode_Explorer",null); };
        }

        internal static GraphicsPath Round(RectangleF r,float radius)
        {
            float d=Math.Max(0.1f,Math.Min(2*radius,Math.Min(r.Width,r.Height)));
            var p=new GraphicsPath();
            p.AddArc(r.Left,r.Top,d,d,180,90); p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
            p.CloseFigure();
            return p;
        }
        internal static void Box(Graphics g,RectangleF r,float radius,Color fill,Color? stroke=null)
        {
            if(r.Width<1 || r.Height<1) return;
            using(var path=Round(r,radius))
            {
                using(var brush=new SolidBrush(fill)) g.FillPath(brush,path);
                if(stroke.HasValue) using(var pen=new Pen(stroke.Value)) g.DrawPath(pen,path);
            }
        }
        internal static void Text(Graphics g,string value,Font font,Color color,Rectangle rect,ContentAlignment align=ContentAlignment.MiddleLeft)
        {
            var flags=TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis |
                TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping;
            if(align==ContentAlignment.MiddleCenter) flags|=TextFormatFlags.HorizontalCenter;
            if(align==ContentAlignment.MiddleRight) flags|=TextFormatFlags.Right;
            TextRenderer.DrawText(g,value,font,rect,color,flags);
        }
        internal static PointF Polar(float x,float y,float radius,double a)
        {
            double t=a*Math.PI/180;
            return new PointF(x+radius*(float)Math.Cos(t),y+radius*(float)Math.Sin(t));
        }
        internal static void Glyph(Graphics g,string id,float x,float y,float size,Color color)
        {
            if(string.IsNullOrEmpty(id)) return;
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(x,y); g.ScaleTransform(size/24f,size/24f);
            using(var p=new Pen(color,1.8f) { StartCap=LineCap.Round, EndCap=LineCap.Round,LineJoin=LineJoin.Round })
            using(var b=new SolidBrush(color))
            {
                switch(id)
                {
                    case "dial":
                        p.Width=3.1f;
                        g.DrawArc(p,2,3,20,20,148,192);
                        g.DrawArc(p,2,3,20,20,9,23);
                        g.FillPolygon(b,new[]{new PointF(10.3f,11.8f),new PointF(20,5.1f),new PointF(13.7f,15.2f)});
                        g.FillEllipse(b,9.3f,10.6f,5.4f,5.4f); break;
                    case "overview":
                        foreach(int j in new[]{3,14}) foreach(int k in new[]{3,14})
                            using(var tile=Round(new RectangleF(j,k,7,7),1.6f)) g.DrawPath(p,tile);
                        break;
                    case "temp":
                        g.DrawArc(p,9,2,6,6,180,180); g.DrawLine(p,9,5,9,13);g.DrawLine(p,15,5,15,13);
                        g.DrawArc(p,7,12,10,10,-53,286);g.DrawLine(p,12,9,12,17);g.FillEllipse(b,10,15,4,4);
                        g.DrawLine(p,18,5,21,5);g.DrawLine(p,18,9,20,9);break;
                    case "history":
                        g.DrawArc(p,3,3,18,18,-155,309);g.DrawLines(p,new[]{new Point(3,3),new Point(3,9),new Point(8,9)});
                        g.DrawLines(p,new[]{new Point(12,7),new Point(12,12),new Point(16,14)});break;
                    case "notes":
                        using(var path=Round(new RectangleF(5,3,15,18),2))g.DrawPath(p,path);
                        for(int i=7;i<=17;i+=5)g.DrawLine(p,3,i,7,i);
                        g.DrawLine(p,10,8,16,8);g.DrawLine(p,10,12,15,12);break;
                    case "folder":
                        g.DrawPolygon(p,new[]{new Point(2,5),new Point(9,5),new Point(11,8),new Point(22,8),new Point(20,20),new Point(3,20)});
                        g.DrawLine(p,3,11,21,11);break;
                    case "play": g.FillPolygon(b,new[]{new Point(6,3),new Point(21,12),new Point(6,21)});break;
                    case "pause": g.FillRectangle(b,5,4,5,16);g.FillRectangle(b,14,4,5,16);break;
                    case "stop": Box(g,new RectangleF(4,4,16,16),3,color);break;
                    case "cpu":
                        using(var chip=Round(new RectangleF(5,5,14,14),2))g.DrawPath(p,chip);
                        for(int i=8;i<=16;i+=4) {g.DrawLine(p,i,2,i,5);g.DrawLine(p,i,19,i,22);g.DrawLine(p,2,i,5,i);g.DrawLine(p,19,i,22,i);}
                        g.DrawRectangle(p,9,9,6,6);break;
                    case "apps":
                        g.DrawLine(p,4,20,4,12);g.DrawLine(p,10,20,10,4);g.DrawLine(p,16,20,16,9);g.DrawLine(p,21,20,21,15);break;
                    case "ram":
                        g.DrawRectangle(p,2,6,20,11);
                        for(int i=5;i<=19;i+=3){g.DrawLine(p,i,10,i,13);g.DrawLine(p,i,17,i,19);}
                        break;
                    case "disk":
                        g.DrawPolygon(p,new[]{new Point(2,14),new Point(6,5),new Point(18,5),new Point(22,14),new Point(22,20),new Point(2,20)});
                        g.DrawLine(p,2,14,22,14);g.FillEllipse(b,16,16,2,2);break;
                    case "gpu":
                        g.DrawRectangle(p,2,5,20,13);g.DrawEllipse(p,5,8,7,7);g.DrawLine(p,16,9,19,9);g.DrawLine(p,16,13,19,13);g.DrawLine(p,6,20,14,20);break;
                    case "board":
                        g.DrawRectangle(p,4,2,16,20);g.DrawRectangle(p,7,6,6,6);g.DrawLine(p,16,6,16,12);g.DrawLine(p,7,16,15,16);g.DrawLine(p,7,19,12,19);break;
                    case "report":
                        g.DrawPolygon(p,new[]{new Point(5,2),new Point(14,2),new Point(20,8),new Point(20,22),new Point(5,22)});
                        g.DrawLines(p,new[]{new Point(14,3),new Point(14,8),new Point(19,8)});g.DrawLine(p,9,13,16,13);g.DrawLine(p,9,17,14,17);break;
                    case "plus":g.DrawLine(p,4,12,20,12);g.DrawLine(p,12,4,12,20);break;
                    case "search":g.DrawEllipse(p,3,3,13,13);g.DrawLine(p,14,14,21,21);break;
                    case "right": g.DrawLines(p,new[]{new Point(9,5),new Point(16,12),new Point(9,19)});break;
                    case "down":g.DrawLines(p,new[]{new Point(5,9),new Point(12,16),new Point(19,9)});break;
                    case "alert":
                        g.DrawPolygon(p,new[]{new Point(12,2),new Point(22,20),new Point(2,20)});
                        g.DrawLine(p,12,9,12,13);g.FillEllipse(b,11,15,2,2);break;
                    case "check":
                        g.DrawEllipse(p,2,2,20,20);g.DrawLines(p,new[]{new Point(7,12),new Point(11,16),new Point(17,9)});break;
                    case "help":
                        g.DrawEllipse(p,2,2,20,20);g.DrawArc(p,9,6,6,6,-160,228);g.DrawLine(p,12,12,12,14);g.FillEllipse(b,11,16,2,2);break;
                    case "info":
                        g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,11,12,17);g.FillEllipse(b,11,6,2,2);break;
                    case "lock":
                        using(var box=Round(new RectangleF(4,10,16,11),2))g.DrawPath(p,box);
                        g.DrawArc(p,7,2,10,11,180,180);g.DrawLine(p,7,7,7,10);g.DrawLine(p,17,7,17,10);g.DrawLine(p,12,14,12,17);break;
                    case "off":
                        g.DrawArc(p,3,3,18,18,-55,290);g.DrawLine(p,12,2,12,11);break;
                    case "pulse":
                        g.DrawLines(p,new[]{new Point(1,12),new Point(6,12),new Point(9,4),new Point(14,20),new Point(18,12),new Point(23,12)});break;
                }
            }
            g.Restore(state);
        }
    }

    internal class PanelEx : Panel
    {
        internal bool Card;
        internal Color Fill=UI.Surface, Stroke=UI.Edge;
        internal int Radius=14;
        internal PanelEx(bool card=false)
        {
            DoubleBuffered=true; ResizeRedraw=true; Card=card;
            BackColor=card ? Color.Transparent : UI.Canvas;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            if(!Card) return;
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            UI.Box(e.Graphics,new RectangleF(0.5f,0.5f,Width-1.6f,Height-1.6f),Radius*e.Graphics.DpiX/96f,Fill,Stroke);
        }
    }

    internal enum ActionStyle { Normal, Primary, Danger, Sidebar, Segment, Outline, Text, Review }
    internal sealed class DialButton : Button
    {
        internal ActionStyle Kind;
        internal string Symbol;
        internal bool Active, Compact;
        bool hover,held;
        internal DialButton()
        {
            FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|
                ControlStyles.Opaque|ControlStyles.ResizeRedraw,true);
            UseVisualStyleBackColor=false; Cursor=Cursors.Hand; ForeColor=UI.Ink;
        }
        protected override void OnMouseEnter(EventArgs e) { hover=true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover=held=false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { held=true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { held=false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor=Enabled?Cursors.Hand:Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            UI.PaintSurface(this,g);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float s=g.DpiX/96f;
            Color fill=UI.Raised, fg=UI.Ink;
            Color? stroke=UI.Edge;
            bool side=Kind==ActionStyle.Sidebar;
            bool select=Kind==ActionStyle.Segment;
            if(Kind==ActionStyle.Primary) {fill=UI.Accent;fg=UI.Canvas;stroke=null;}
            if(Kind==ActionStyle.Danger) {fill=Color.FromArgb(190,66,60); fg=Color.White;stroke=null;}
            if(Kind==ActionStyle.Review)
            {
                fill=UI.Tint(UI.Surface,UI.Amber,Active?21:8);fg=UI.Amber;
                stroke=UI.Tint(UI.Surface,UI.Amber,Active?75:26);
            }
            if(Kind==ActionStyle.Outline) {fill=UI.Tint(UI.Surface,UI.Red,6);fg=UI.Red;stroke=UI.Tint(UI.Surface,UI.Red,28);}
            if(side || select || Kind==ActionStyle.Text)
            {
                fill=Active ? (side ? UI.Active : UI.Raised) : Color.Transparent;
                fg=Active ? UI.Accent : UI.Muted; stroke=null;
            }
            if(!Enabled) { fill=UI.Raised;fg=UI.Dim;stroke=null; }
            else if(hover && !held) fill=fill==Color.Transparent ? UI.Raised : UI.Tint(fill,Color.White,8);
            else if(held) fill=UI.Tint(fill==Color.Transparent?UI.Raised:fill,UI.Canvas,20);
            UI.Box(g,new RectangleF(.6f,.6f,Width-1.6f,Height-1.6f),s*(select ? 6 : 9),fill,stroke);
            bool symbol=!string.IsNullOrEmpty(Symbol);
            int iSize=(int)((side ? 20 : 16)*s),gap=symbol?(int)((side?12:8)*s):0;
            int textSize=TextRenderer.MeasureText(g,Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;
            int x=side && !Compact ? (int)(15*s) : Math.Max(0,(Width-(symbol?iSize+gap:0)-textSize)/2);
            if(symbol)
            {
                UI.Glyph(g,Symbol,Compact ? (Width-iSize)*0.5f : x,(Height-iSize)*.5f,iSize,fg);
                x+=iSize+gap;
            }
            if(!Compact) UI.Text(g,Text,Font,fg,new Rectangle(x,0,Math.Max(0,Width-x-1),Height));
            if(Focused && ShowFocusCues) UI.Box(g,new RectangleF(3,3,Width-7,Height-7),6*s,Color.Transparent,fg);
        }
    }

    internal sealed class SwitchBox : CheckBox
    {
        internal SwitchBox()
        {
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|
                ControlStyles.ResizeRedraw|ControlStyles.Opaque,true);
            ForeColor=UI.Ink; Cursor=Cursors.Hand;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            UI.PaintSurface(this,g);
            float s=g.DpiX/96f;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var bounds=new RectangleF(1,(Height-18*s)*.5f,32*s,18*s);
            UI.Box(g,bounds,9*s,Checked ? UI.Accent : Color.FromArgb(72,79,88));
            using(var dot=new SolidBrush(Checked ? UI.Canvas : UI.Ink))
                g.FillEllipse(dot,bounds.Left+(Checked?17:3)*s,bounds.Top+3*s,12*s,12*s);
            UI.Text(g,Text,Font,Checked ? ForeColor : UI.Muted,new Rectangle((int)(42*s),0,Width-(int)(42*s),Height));
            if(Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g,ClientRectangle,ForeColor,UI.Surface);
        }
    }

    internal sealed class DialInput : TextBox
    {
        const int PaintMessage=0x000F,PrintClientMessage=0x0318;
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if((m.Msg!=PaintMessage && m.Msg!=PrintClientMessage) || Focused || TextLength!=0 || !IsHandleCreated)return;
            using(var g=m.Msg==PrintClientMessage && m.WParam!=IntPtr.Zero ? Graphics.FromHdc(m.WParam) : CreateGraphics())
                UI.Text(g,AccessibleName,Font,UI.Dim,ClientRectangle);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e);Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e);Invalidate(); }
    }

    internal sealed class DialGrid : DataGridView
    {
        internal DialGrid() { DoubleBuffered=true; UI.Scroll(this); UI.Scroll(VerticalScrollBar); UI.Scroll(HorizontalScrollBar); }
    }
}
