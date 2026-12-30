using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DialEX
{
    internal sealed partial class MainWindow : Form
    {
        static readonly Color Ink=UI.Ink, Muted=UI.Muted, Amber=UI.Amber;
        readonly Journal journal;
        readonly float scale;
        readonly PanelEx nav=new PanelEx(), head=new PanelEx(), body=new PanelEx(), rail=new PanelEx(), fill=new PanelEx();
        readonly PanelEx[] pages={new PanelEx(),new PanelEx(),new PanelEx(),new PanelEx()};
        readonly DialButton[] tabs=new DialButton[4], times=new DialButton[4];
        readonly int[] lengths={10,30,60,120};
        readonly ToolTip tip=new ToolTip { AutoPopDelay=10000 };
        DialButton inspect,categoryFilter,reviewOnly;
        const string AllCategories="Tutte le categorie";
        string selectedFilter=AllCategories;
        readonly DialInput processQuery=new DialInput();
        PanelEx processSearch;
        Label noProcesses;
        int sortColumn=3;
        bool descending=true;
        readonly DialInput note=new DialInput(), searchLog=new DialInput(), searchHistory=new DialInput();
        readonly PanelEx[] cards=new PanelEx[4];
        readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
        readonly PanelEx periods=new PanelEx(true), resultBox=new PanelEx(true), processesBox=new PanelEx(true);
        readonly PanelEx analysisChart=new PanelEx(true), historyBox=new PanelEx(true), logBox=new PanelEx(true);
        readonly PanelEx editor=new PanelEx(true), preview=new PanelEx(), intro=new PanelEx(true);
        readonly PanelEx[] steps={new PanelEx(true),new PanelEx(true),new PanelEx(true)};
        DialButton start, openReport, addNote, showHistory, openFolder, manage, kind;
        Label status, resultTitle, resultText, compare, context, noteLink, title, caption, logTitle, historyTitle;
        Label noHistory,noNotes,emptyTitle,emptyText,logCount,historyCount;
        PanelEx noteFrame, logSearch, historySearch;
        DataGridView processes, logGrid, history;
        List<Report> saved;
        List<LogEntry> entries=new List<LogEntry>();
        Report current;
        CancellationTokenSource stop;
        int selected, percent, duration=1;
        bool closing, narrow, initialized;
        string Kind { get { return kind.Text; } }
        int S(int v) { return (int)Math.Round(scale*v); }

        Font Face(float size,bool bold=false,bool italic=false)
        {
            string key=size.ToString(System.Globalization.CultureInfo.InvariantCulture)+":"+bold+":"+italic;
            Font f;
            if(!fonts.TryGetValue(key,out f))
            {
                f=new Font("Segoe UI",size,(bold?FontStyle.Bold:FontStyle.Regular)|(italic?FontStyle.Italic:FontStyle.Regular),GraphicsUnit.Point);
                fonts.Add(key,f);
            }
            return f;
        }
        void Place(Control c,int x,int y,int w,int h)
        {
            c.SetBounds(S(x),S(y),Math.Max(0,S(x+w)-S(x)),Math.Max(0,S(y+h)-S(y)));
        }
        Label LabelOn(Control parent,string text,float size,Color color,bool bold=false)
        {
            var l=new Label { Text=text, AutoEllipsis=true, ForeColor=color, BackColor=Color.Transparent,
                Font=Face(size,bold), UseMnemonic=false, TextAlign=ContentAlignment.MiddleLeft };
            parent.Controls.Add(l); return l;
        }
        DialButton ButtonOn(Control parent,string text,ActionStyle style,string symbol,EventHandler click)
        {
            var b=new DialButton { Text=text, Kind=style, Symbol=symbol,Font=Face(style==ActionStyle.Segment ? 9.5f : style==ActionStyle.Sidebar ? 10.5f : 10,true) };
            b.Click+=click;
            parent.Controls.Add(b);
            return b;
        }
        PanelEx Field(Control parent,TextBox input,string hint,bool search)
        {
            var frame=new PanelEx(true) { Fill=UI.Canvas, Radius=9 };
            parent.Controls.Add(frame);
            input.BorderStyle=BorderStyle.None;input.BackColor=UI.Canvas;input.ForeColor=Ink;input.Font=Face(10);
            input.AccessibleName=hint;
            frame.Controls.Add(input);
            frame.Cursor=Cursors.IBeam;
            frame.Click+=delegate { input.Focus(); };
            frame.Paint+=delegate(object sender,PaintEventArgs e)
            {
                if(search) UI.Glyph(e.Graphics,"search",S(12),(frame.Height-S(17))/2,S(17),Muted);
            };
            frame.Resize+=delegate
            {
                int left=S(search ? 37 : 13);
                int h=input.PreferredHeight;
                input.SetBounds(left,(frame.Height-h)/2,Math.Max(S(10),frame.Width-left-S(11)),h);
            };
            EventHandler change=delegate
            {
                frame.Stroke=input.Focused ? UI.Accent : UI.Edge;frame.Invalidate();
            };
            input.Enter+=change;input.Leave+=change;
            return frame;
        }
        DataGridView Grid(Panel parent,params string[] columns)
        {
            var g=new DialGrid { AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,ReadOnly=true,
                BackgroundColor=UI.Surface,BorderStyle=BorderStyle.None,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,
                RowHeadersVisible=false,GridColor=UI.Edge,EnableHeadersVisualStyles=false,MultiSelect=false,
                ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,ColumnHeadersHeight=S(35),
                ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill };
            g.RowTemplate.Height=S(42);g.RowTemplate.MinimumHeight=S(37);
            g.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle { BackColor=UI.Raised, ForeColor=Muted, SelectionBackColor=UI.Raised,
                SelectionForeColor=Muted,Font=Face(9,true),Padding=new Padding(S(10),0,0,0) };
            g.DefaultCellStyle=new DataGridViewCellStyle { ForeColor=Ink, BackColor=UI.Surface, Font=Face(10),
                Padding=new Padding(S(10),S(7),S(4),S(7)), SelectionBackColor=UI.Row,SelectionForeColor=Ink };
            foreach(string label in columns)
            {
                var parts=label.Split('|');
                g.Columns.Add(new DataGridViewTextBoxColumn { HeaderText=parts[0], FillWeight=int.Parse(parts[1]),
                    SortMode=DataGridViewColumnSortMode.NotSortable, MinimumWidth=S(42) });
            }
            parent.Controls.Add(g);g.CellPainting+=PaintCell;
            return g;
        }
        public MainWindow(Journal data)
        {
            journal=data;
            AutoScaleMode=AutoScaleMode.None;
            using(var g=CreateGraphics()) scale=g.DpiX/96f;
            Text=App.Name; Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            UI.Dark(this);
            Font=Face(10); DoubleBuffered=true; BackColor=UI.Canvas;
            StartPosition=FormStartPosition.CenterScreen;
            Size screen=Screen.FromControl(this).WorkingArea.Size;
            MinimumSize=new Size(Math.Min(screen.Width,S(830)),Math.Min(screen.Height,S(595)));
            ClientSize=new Size(Math.Min(S(1220),screen.Width-S(48)),Math.Min(S(814),screen.Height-S(75)));
            Controls.AddRange(new Control[]{nav,head,body,rail});
            status=LabelOn(this,"",9,Muted); status.BackColor=UI.Canvas;
            rail.BackColor=UI.Edge;rail.Controls.Add(fill);fill.BackColor=UI.Accent;
            nav.BackColor=UI.Rail;nav.Paint+=PaintNav;
            title=LabelOn(head,"Analisi",20,Ink,true);caption=LabelOn(head,"",9.5f,Muted);
            head.Controls.Add(periods);periods.Fill=UI.Rail;periods.Radius=10;
            for(int i=0;i<times.Length;i++)
            {
                int index=i;
                times[i]=ButtonOn(periods,lengths[i]+" s",ActionStyle.Segment,null,delegate { SetDuration(index); });
                times[i].AccessibleName="Durata di "+lengths[i]+" secondi";
            }
            SetDuration(1);
            start=ButtonOn(head,"Avvia scansione",ActionStyle.Primary,"play",RunScan);
            string[] names={"Analisi","Registro","Cronologia","Temperature"};
            string[] icons={"overview","notes","history","temp"};
            for(int i=0;i<tabs.Length;i++)
            {
                int index=i;
                tabs[i]=ButtonOn(nav,names[i],ActionStyle.Sidebar,icons[i],delegate {Safe(()=>SelectPage(index));});
                tip.SetToolTip(tabs[i],names[i]);
                body.Controls.Add(pages[i]);
            }
            openFolder=ButtonOn(nav,"Cartella dati",ActionStyle.Sidebar,"folder",delegate { Safe(()=>Open(journal.Root)); });
            tip.SetToolTip(openFolder,"Apri cartella locale");
            MakePages(); MakeTemperatures();
            initialized=true;
            Resize+=delegate {LayoutAll();};
            FormClosing+=delegate(object sender,FormClosingEventArgs e)
            {
                if(stop!=null) {closing=true;stop.Cancel();e.Cancel=true;}
            };
            Reload();SelectPage(0);Display(saved.FirstOrDefault());LayoutAll();
            status.Text=current==null ? "La scansione è in sola lettura. I dati restano su questo PC." :
                "Rapporto salvato. Seleziona una riga e scegli «Termina processo…» per cercare le istanze attive adesso.";
        }
        void SetDuration(int index)
        {
            duration=index;
            for(int i=0;i<times.Length;i++)
            {
                times[i].Active=i==index;
                times[i].AccessibleDescription=i==index ? "Durata selezionata" : "";
                times[i].Invalidate();
            }
            intro.Invalidate();
        }

        void MakePages()
        {
            var a=pages[0];
            for(int i=0;i<4;i++)
            {
                int k=i;
                var card=cards[i]=new PanelEx(true);
                card.Cursor=Cursors.Hand;
                card.Click+=delegate { SelectMetric(k); };
                card.Paint+=delegate(object o,PaintEventArgs e){PaintMetric(e.Graphics,card,k);};
                a.Controls.Add(card);
            }
            a.Controls.AddRange(new Control[]{analysisChart,resultBox,processesBox});
            analysisChart.Paint+=DrawMetric;
            FollowChart(analysisChart);
            resultBox.Paint+=PaintDiagnosis;
            resultTitle=LabelOn(resultBox,"",12,Ink,true);
            resultText=LabelOn(resultBox,"",10,Muted); resultText.TextAlign=ContentAlignment.TopLeft;
            openReport=ButtonOn(resultBox,"Rapporto HTML",ActionStyle.Normal,"report",delegate
            {
                Safe(delegate { if(current!=null) Open(journal.HtmlPath(current)); });
            });
            context=LabelOn(processesBox,"Processi",12,Ink,true);
            reviewOnly=ButtonOn(processesBox,"Da verificare",ActionStyle.Review,"alert",delegate
            {
                SetProcessFilter(selectedFilter==ProcessCategory.Review?AllCategories:ProcessCategory.Review);
            });
            reviewOnly.AccessibleName="Mostra solo i processi da verificare";
            tip.SetToolTip(reviewOnly,"Una verifica consigliata non indica un’infezione. Premi per filtrare.");
            categoryFilter=ButtonOn(processesBox,AllCategories,ActionStyle.Normal,"down",delegate {ChooseCategory();});
            categoryFilter.AccessibleName="Filtra processi per categoria o origine";
            inspect=ButtonOn(processesBox,"Dettagli",ActionStyle.Normal,"info",delegate {Safe(ShowEvidence);});
            tip.SetToolTip(inspect,"Controlla la firma del file, la posizione e il motivo della classificazione.");
            inspect.Enabled=false;
            processSearch=Field(processesBox,processQuery,"Cerca",true);
            processQuery.AccessibleName="Cerca processi";
            tip.SetToolTip(processQuery,"Cerca per programma, editore, categoria o origine (Ctrl+F). Esc cancella la ricerca.");
            processQuery.TextChanged+=delegate {ShowProcesses();};
            processQuery.KeyDown+=delegate(object sender,KeyEventArgs e)
            {
                if(e.KeyCode==Keys.Escape){processQuery.Clear(); e.SuppressKeyPress=true;}
            };
            processes=Grid(processesBox,"Processo|17","Categoria|16","Editore / origine|19","CPU|14","RAM max|11","I/O|11","Picco|7","Istanze|7");
            processes.ScrollBars=ScrollBars.Vertical;
            var help=new[]{"Nome del programma","Categoria del file","Editore verificato oppure gruppo di avvio",
                "CPU media sul totale del PC","Picco della RAM privata residente","Media delle letture e scritture, inclusi file, rete e dispositivi",
                "Picco di CPU","Numero massimo di istanze simultanee"};
            for(int i=0;i<help.Length;i++)
            {
                processes.Columns[i].SortMode=DataGridViewColumnSortMode.Programmatic;
                processes.Columns[i].ToolTipText=help[i]+". Fai clic per ordinare.";
            }
            processes.ColumnHeaderMouseClick+=delegate(object sender,DataGridViewCellMouseEventArgs e)
            {
                if(e.ColumnIndex>=0 && e.Button==MouseButtons.Left)SortProcesses(e.ColumnIndex);
            };
            noProcesses=LabelOn(processesBox,"Nessun processo trovato. Cambia la ricerca o il filtro.",10,Muted);
            noProcesses.TextAlign=ContentAlignment.MiddleCenter;
            noProcesses.BackColor=UI.Surface;
            noProcesses.BringToFront();
            processes.CellDoubleClick+=delegate(object o,DataGridViewCellEventArgs e){if(e.RowIndex>=0)Safe(ShowEvidence);};
            manage=ButtonOn(processesBox,"Termina processo…",ActionStyle.Outline,"off",delegate { Safe(ManageProcess); });
            manage.Enabled=false;
            processes.SelectionChanged+=delegate {UpdateManage();};
            tip.SetToolTip(manage,"Verifica l’istanza prima di chiedere la chiusura o terminarla.");
            compare=LabelOn(a,"",9,Muted);

            a.Controls.Add(preview);
            intro.Paint+=PaintIntro;
            preview.Controls.Add(intro);
            emptyTitle=LabelOn(intro,"",24,Ink,true);
            emptyText=LabelOn(intro,"",11,Muted);
            for(int i=0;i<3;i++)
            {
                int k=i;preview.Controls.Add(steps[i]);
                steps[i].Paint+=delegate(object o,PaintEventArgs e) { PaintStep(e.Graphics,k); };
            }

            var b=pages[1];
            b.Controls.AddRange(new Control[]{editor,logBox});
            noteLink=LabelOn(editor,"",10,Muted);
            kind=ButtonOn(editor,"Intervento",ActionStyle.Normal,"down",delegate{ ChooseKind(); });
            kind.AccessibleName="Tipo di nota";
            noteFrame=Field(editor,note,"Descrivi l’intervento o l’osservazione",false);note.MaxLength=2000;
            note.TextChanged+=delegate {addNote.Enabled=!string.IsNullOrWhiteSpace(note.Text);};
            addNote=ButtonOn(editor,"Registra",ActionStyle.Primary,"plus",delegate
            {
                Safe(delegate
                {
                    if(string.IsNullOrWhiteSpace(note.Text)) return;
                    journal.Add(Kind,note.Text.Trim(),current==null ? "" : current.Id);
                    note.Clear(); searchLog.Clear(); RefreshLog();status.Text="Voce salvata nel registro locale.";
                });
            });
            addNote.Enabled=false;
            logTitle=LabelOn(logBox,"Attività",12,Ink,true);
            logCount=LabelOn(logBox,"",9.5f,Muted);
            logSearch=Field(logBox,searchLog,"Cerca nel registro",true);
            logGrid=Grid(logBox,"Data e ora|23","Tipo|20","Dettaglio|57");
            logGrid.Columns[2].DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            logGrid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            noNotes=LabelOn(logBox,"",11,Muted);noNotes.TextAlign=ContentAlignment.MiddleCenter;
            searchLog.TextChanged+=delegate{ FilterLog(); };

            pages[2].Controls.Add(historyBox);
            historyTitle=LabelOn(historyBox,"Scansioni",12,Ink,true);
            historyCount=LabelOn(historyBox,"",9.5f,Muted);
            historySearch=Field(historyBox,searchHistory,"Cerca per data o risultato",true);
            history=Grid(historyBox,"Data e ora|23","Durata|11","CPU media|21","Senza agenti|16","Risultato|29");
            history.Columns[4].DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            history.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            history.CellDoubleClick+=delegate(object sender,DataGridViewCellEventArgs e) {if(e.RowIndex>=0) ViewSelected();};
            showHistory=ButtonOn(historyBox,"Mostra analisi",ActionStyle.Primary,"overview",delegate {ViewSelected();});
            noHistory=LabelOn(historyBox,"",11,Muted);noHistory.TextAlign=ContentAlignment.MiddleCenter;
            searchHistory.TextChanged+=delegate {FilterHistory();};
        }

        void LayoutAll()
        {
            if(!initialized || ClientSize.Width<=0 || ClientSize.Height<=0) return;
            int w=(int)Math.Round(ClientSize.Width/scale), h=(int)Math.Round(ClientSize.Height/scale);
            narrow=w<1080;
            int left=narrow ? 68 : 190;
            int gap=w<1000 ? 16 : 26;
            int width=w-left-gap*2, bar=h<700 ? 75 : 92, height=h-bar-47;
            Place(nav,0,0,left,h);
            var order=new[]{0,3,2,1};
            for(int i=0;i<order.Length;i++)
            {
                var tab=tabs[order[i]];tab.Compact=narrow;
                Place(tab,12,122+i*51,left-24,44);tab.Invalidate();
            }
            openFolder.Compact=narrow; Place(openFolder,12,h-124,left-24,44);nav.Invalidate();
            Place(head,left+gap,0,width,bar);
            int offset=bar<85 ? 5 : 13;
            Place(title,0,offset,width-424,39); Place(caption,1,offset+39,width-414,22);
            Place(periods,width-404,(bar-42)/2,218,42);
            for(int i=0;i<4;i++) Place(times[i],5+i*52,5,52,32);
            Place(start,width-172,(bar-42)/2,172,42);
            Place(body,left+gap,bar,width,height);
            Place(rail,left,h-34,w-left,2);Place(fill,0,0,(w-left)*percent/100,2);
            Place(status,left+gap,h-32,width,32);
            foreach(var p in pages) Place(p,0,0,width,height);
            int spacing=width<820 ? 10 : 14;
            int kpi=height<560 ? 96 : height<655 ? 109 : 121;
            for(int i=0;i<4;i++)
            {
                int x=(width+spacing)*i/4, right=(width+spacing)*(i+1)/4-spacing;
                Place(cards[i],x,0,right-x,kpi);
            }
            int y=kpi+spacing, chartH=Math.Max(136,Math.Min(220,(int)(height*.283)));
            int chartW=(int)(width*.585);
            int advice=width-chartW-spacing;
            Place(analysisChart,0,y,chartW,chartH);
            Place(resultBox,chartW+spacing,y,advice,chartH);
            Place(resultTitle,48,chartH<160?8:15,advice-62,29);
            resultText.Font=Face(chartH<160?9.25f:10);
            Place(resultText,17,chartH<160?37:52,advice-34,chartH-(chartH<160?84:103));
            Place(openReport,16,chartH-48,164,34);
            int startY=y+chartH+spacing, remain=height-startY-(height<545?0:30);
            Place(processesBox,0,startY,width,remain);
            bool compact=width<920;
            int searchStart=width<810?86:compact?217:302;
            Place(context,13,9,width<810?0:123,38);
            Place(reviewOnly,width<810?14:139,10,compact?63:151,35);
            Place(processSearch,searchStart,10,width-524-searchStart,35);
            processQuery.AccessibleName=width-524-searchStart<143?"Cerca":"Cerca processi";
            Place(categoryFilter,width-514,10,189,35);
            Place(inspect,width-315,10,103,35);
            Place(manage,width-202,10,186,35);
            processes.Columns[7].Visible=width>=950;
            processes.Columns[6].Visible=width>=905;
            processes.Columns[1].MinimumWidth=S(132);
            processes.Columns[3].MinimumWidth=S(86);
            processes.Columns[4].MinimumWidth=S(99);
            processes.Columns[5].MinimumWidth=S(99);
            processes.Columns[6].MinimumWidth=S(65);
            processes.Columns[7].MinimumWidth=S(73);
            processes.Columns[2].HeaderText=compact?"Origine":"Editore / origine";
            processes.ColumnHeadersDefaultCellStyle.Padding=new Padding(S(5),0,0,0);
            processes.DefaultCellStyle.Padding=new Padding(S(5),S(7),S(2),S(7));
            processes.DefaultCellStyle.Font=Face(compact?9:9.5f);
            ReviewCount(width);
            Place(processes,10,54,width-20,remain-65);
            Place(noProcesses,11,90,width-22,remain-104);
            Place(compare,0,height-27,width,height<545?0:27);

            Place(preview,0,0,width,height);
            int stepH=Math.Max(145,Math.Min(201,height/3)),heroH=height-stepH-spacing;
            Place(intro,0,0,width,heroH);
            int x0=width<800 ? 24 : 38;
            emptyTitle.Font=Face(width<820 ? 21 : 26,true);
            Place(emptyTitle,x0,heroH/2-61,width*56/100-x0,96);
            Place(emptyText,x0+2,heroH/2+45,width*53/100-x0,67);
            for(int i=0;i<3;i++)
            {
                int x=(width+spacing)*i/3;
                Place(steps[i],x,heroH+spacing,(width+spacing)*(i+1)/3-spacing-x,stepH);
            }
            Place(editor,0,0,width,108);Place(noteLink,17,9,width-35,31);
            Place(kind,16,48,154,42);Place(noteFrame,181,48,width-338,42);
            Place(addNote,width-146,48,130,42);
            Place(logBox,0,122,width,height-122);Place(logTitle,16,14,76,36);
            Place(logCount,99,15,width-416,36);Place(logSearch,width-294,13,277,39);
            Place(logGrid,10,65,width-20,height-199);Place(noNotes,26,99,width-52,height-240);
            Place(historyBox,0,0,width,height);Place(historyTitle,17,15,91,36);
            Place(historyCount,114,15,width-574,36);Place(historySearch,width-455,13,266,39);
            Place(showHistory,width-175,13,158,39);
            Place(history,10,65,width-20,height-79);Place(noHistory,18,98,width-36,height-141);
            LayoutTemperatures(width,height);
        }
        void ChooseKind()
        {
            var menu=new ContextMenuStrip { BackColor=UI.Surface,ForeColor=UI.Ink,ShowImageMargin=false,Font=Font,Renderer=new DarkMenu() };
            foreach(string text in new[]{"Intervento","Osservazione","Proposta","Ripristino"})
            {
                string choice=text;
                var item=menu.Items.Add(choice,null,delegate { kind.Text=choice;note.Focus(); });
                item.Padding=new Padding(S(10),S(7),S(10),S(7));
            }
            menu.Closed+=delegate {menu.Dispose();};menu.Show(kind,0,kind.Height+S(3));
        }
        sealed class DarkMenu:ToolStripProfessionalRenderer
        {
            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                using(var b=new SolidBrush(e.Item.Selected ? UI.Active : UI.Surface))
                    e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));
            }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            { e.TextColor=e.Item.Selected?UI.Accent:Ink; base.OnRenderItemText(e); }
        }

        void PageHeading()
        {
            title.Text=tabs[selected].Text;
            if(selected==0)
            {
                caption.Text=stop!=null ? "Scansione in corso" : current==null ? "Diagnostica delle prestazioni" :
                    App.Local(current.Started)+"   ·   "+current.Seconds.ToString("0.#")+" s";
            }
            else if(selected==1) caption.Text="Verifiche, interventi e note";
            else if(selected==2) caption.Text="Confronta le misure salvate su questo PC";
            else caption.Text="Sensori hardware";
        }
        void SelectPage(int n)
        {
            selected=n;
            for(int i=0;i<tabs.Length;i++)
            {
                tabs[i].Active=n==i; tabs[i].Invalidate();
                pages[i].Visible=n==i;
            }
            PageHeading();
            if(stop==null) status.Text=n==1 ? "Le note sono salvate solo su questo PC." :
                n==2 ? "Seleziona una scansione e premi «Mostra analisi» oppure fai doppio clic sulla riga." :
                current==null ? "La scansione è in sola lettura. I dati restano su questo PC." :
                "Seleziona una riga e scegli «Termina processo…» per verificare le istanze attive.";
            if(n==1) RefreshLog();
            if(n==3) OpenTemperatures();
            if(n==0) UpdateManage();
            nav.Invalidate();
        }

        static bool Match(string field,string query)
        {return string.IsNullOrEmpty(query) || (field??"").IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0;}
        void RefreshLog()
        {
            entries=journal.Recent(300); FilterLog();
            noteLink.Text=current==null ? "Nuova nota per questo PC" : "Nuova nota per la scansione del "+App.Local(current.Started);
        }
        void FilterLog()
        {
            logGrid.Rows.Clear();
            string q=searchLog.Text.Trim();
            foreach(var item in entries)
            {
                if(!Match(item.Kind+" "+item.Text+" "+App.Local(item.When),q))continue;
                int row=logGrid.Rows.Add(App.Local(item.When),item.Kind,item.Text);
                logGrid.Rows[row].Cells[2].ToolTipText=item.Origin+(string.IsNullOrEmpty(item.Scan) ? "" : " · "+item.Scan);
            }
            logGrid.ClearSelection();
            logCount.Text=logGrid.RowCount+(logGrid.RowCount==1?" voce":" voci")+(entries.Count==300?" · ultime 300":"");
            noNotes.Text=entries.Count==0?"Le verifiche e le tue note compariranno qui.":"Nessuna voce corrisponde alla ricerca.";
            noNotes.Visible=logGrid.RowCount==0; logGrid.Visible=logGrid.RowCount>0;
        }
        void Reload()
        {
            saved=journal.History(100); FilterHistory();
        }
        void FilterHistory()
        {
            if(saved==null)return;
            history.Rows.Clear();
            foreach(var r in saved)
            {
                if(!Match(App.Local(r.Started)+" "+r.Finding,searchHistory.Text.Trim()))continue;
                int i=history.Rows.Add(App.Local(r.Started),r.Seconds.ToString("0.#")+" s",App.Pc(r.Cpu),App.Pc(r.Other),r.Finding);
                history.Rows[i].Tag=r;
            }
            historyCount.Text=history.RowCount+(history.RowCount==1?" misura":" misure");
            showHistory.Enabled=history.RowCount>0;
            noHistory.Text=saved.Count==0?"Avvia la prima scansione per iniziare la cronologia.":"Nessuna scansione corrisponde alla ricerca.";
            noHistory.Visible=history.RowCount==0;history.Visible=history.RowCount>0;
        }
        void ViewSelected()
        {
            if(history.CurrentRow==null) return;
            var old=history.CurrentRow.Tag as Report;
            if(old==null)return;
            Display(liveReport!=null && old.Id==liveReport.Id ? liveReport : old);
            SelectPage(0);
        }
        void Display(Report r)
        {
            current=r;cpuPointer=-1;
            foreach(Control c in pages[0].Controls) c.Visible=c==preview ? r==null : r!=null;
            PageHeading();
            if(r==null)
            {
                emptyTitle.Text="Individua cosa\nrallenta il PC.";
                emptyText.Text="Avvia una scansione mentre lavori. Dial AI EX mostra i processi più attivi e le risorse che utilizzano.";
                return;
            }
            string[] hints={"CPU media di tutti i processi","CPU esclusi ChatGPT, Codex, i loro discendenti e Dial AI EX",
                "Minimo di memoria fisica disponibile","Attività media del disco più occupato"};
            string[] values={App.Pc(r.Cpu),App.Pc(r.Other),App.Gb(r.Free),App.Pc(r.Disk)};
            for(int i=0;i<4;i++)
            {
                tip.SetToolTip(cards[i],hints[i]+". Clic per il grafico · Alt+"+(i+1));
                cards[i].AccessibleName=hints[i]+" "+values[i];
                cards[i].AccessibleRole=AccessibleRole.StaticText;
                cards[i].Invalidate();
            }
            SelectMetric(0);
            resultTitle.Text=r.Finding;
            resultText.Text=r.Actions.FirstOrDefault()??"Apri il rapporto per i dettagli.";
            tip.SetToolTip(resultText,string.Join("\n",r.Actions.Concat(r.Warnings)));
            tip.SetToolTip(resultTitle,r.Finding);
            analysisChart.Invalidate();resultBox.Invalidate();
            int index=saved.FindIndex(v=>v.Id==r.Id);
            compare.Text=r.Compare(index>=0 && index+1<saved.Count?saved[index+1]:null);
            tip.SetToolTip(compare,compare.Text);
            selectedFilter=AllCategories;
            sortColumn=3; descending=true;
            if(processQuery.TextLength>0)processQuery.Clear();else ShowProcesses();
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            if(selected==0 && current!=null && (keyData&Keys.Modifiers)==Keys.Alt)
            {
                int index=(int)(keyData&Keys.KeyCode)-(int)Keys.D1;
                if(index>=0 && index<4) { SelectMetric(index);return true; }
            }
            if(keyData==(Keys.Control|Keys.F))
            {
                TextBox search=selected==0 && current!=null?processQuery:selected==1?searchLog:selected==2?searchHistory:null;
                if(search!=null){search.Focus();search.SelectAll();return true;}
            }
            return base.ProcessCmdKey(ref msg,keyData);
        }
        internal void SortProcesses(int column)
        {
            descending=column==sortColumn?!descending:column>=3;
            sortColumn=column;
            ShowProcesses();
        }
        static string DisplayOrigin(Work p)
        {
            return p.Group==App.Other ? (string.IsNullOrEmpty(p.Publisher)?"—":p.Publisher) : p.Group;
        }
        internal static IOrderedEnumerable<Work> OrderProcesses(IEnumerable<Work> rows,int column,bool reverse)
        {
            if(column<=2)
            {
                Func<Work,string> text=p=>column==0?p.Name:column==1?p.Category:DisplayOrigin(p);
                return (reverse?rows.OrderByDescending(text,StringComparer.CurrentCultureIgnoreCase):
                    rows.OrderBy(text,StringComparer.CurrentCultureIgnoreCase)).ThenByDescending(p=>p.Mean);
            }
            Func<Work,double> value=p=>column==3?p.Mean:column==4?p.PeakRamMiB:column==5?p.IoMiBs:column==6?p.Peak:p.MaxCount;
            return rows.OrderBy(p=>value(p)<0).ThenBy(p=>reverse?-value(p):value(p)).ThenBy(p=>p.Name);
        }
        void ShowProcesses()
        {
            if(current==null)return;
            processes.SuspendLayout();
            try
            {
                processes.Rows.Clear();
                string q=processQuery.Text.Trim();
                var matching=current.Processes.Where(t=>MatchesProcess(t,selectedFilter) &&
                    Match(t.Name+" "+t.Publisher+" "+t.Group+" "+t.Category,q));
                foreach(var p in OrderProcesses(matching,sortColumn,descending))
                {
                    int index=processes.Rows.Add(p.Name,p.Category??ProcessCategory.Legacy,DisplayOrigin(p),App.Pc(p.Mean),
                        App.Ram(p.PeakRamMiB),App.Rate(p.IoMiBs),App.Pc(p.Peak),p.MaxCount);
                    var row=processes.Rows[index];
                    row.Tag=p;
                    row.Cells[1].ToolTipText=p.Reason;
                    row.Cells[3].ToolTipText="Picco CPU "+App.Pc(p.Peak)+" · fino a "+p.MaxCount+" istanze";
                    row.Cells[4].ToolTipText="Picco della RAM privata · "+App.Ram(p.PeakRamMiB);
                    row.Cells[4].Style.ForeColor=UI.Lilac;
                    row.Cells[5].ToolTipText="Lettura "+App.Rate(p.ReadMiBs)+" · scrittura "+App.Rate(p.WriteMiBs)+" · inclusi rete e dispositivi";
                    row.Cells[5].Style.ForeColor=UI.Cyan;
                    row.Cells[2].ToolTipText=p.Group+" · "+(string.IsNullOrEmpty(p.Publisher)?"Editore non disponibile":p.Publisher);
                    row.Cells[0].ToolTipText=p.Name+" · "+(p.Location??ProcessCategory.Missing);
                }
                foreach(DataGridViewColumn col in processes.Columns)
                    col.HeaderCell.SortGlyphDirection=col.Index!=sortColumn?SortOrder.None:descending?SortOrder.Descending:SortOrder.Ascending;
                noProcesses.Visible=processes.RowCount==0;
                context.Text="Processi · "+processes.RowCount;
                categoryFilter.Text=selectedFilter;
                ReviewCount((int)(processesBox.Width/scale));
                processes.CurrentCell=null;
                processes.ClearSelection();UpdateManage();
            }
            finally { processes.ResumeLayout(); }
        }
        void Progress(int value,string message)
        {
            percent=value; fill.Width=(int)(rail.ClientSize.Width*value/100d); status.Text=message;
            if(stop!=null && current==null)
            {
                emptyTitle.Text="Scansione in corso";
                emptyText.Text=message;
                intro.Invalidate();
            }
            if(stop!=null && selected==0)caption.Text="Scansione in corso   ·   "+value+"%";
        }
        internal void ShowFresh(Report report)
        {
            liveReport = report;
            Reload();
            Display(report);
            SelectPage(0);
        }
        async void RunScan(object sender, EventArgs args)
        {
            if (stop != null) { stop.Cancel(); start.Enabled = false; status.Text = "Annullamento in corso…"; return; }
            int seconds = lengths[duration];
            stop = new CancellationTokenSource();
            liveReport = null;
            UpdateManage();
            var token = stop.Token;
            start.Text="Annulla"; start.Symbol="stop"; periods.Enabled=false; Progress(1,"Preparazione…");
            var progress = new Progress<Tuple<int,string>>(v => { if(stop != null) Progress(v.Item1,v.Item2); });
            var channel = (IProgress<Tuple<int,string>>)progress;
            try
            {
                var report = await Task.Run(() => journal.Scan(seconds, token, (n, msg) => channel.Report(Tuple.Create(n,msg))));
                bool monitoring = selected == 3;
                ShowFresh(report);
                if (monitoring) SelectPage(3);
                Progress(100, report.Warnings.Count > 0 ? "Scansione completata con avvisi. Consulta il rapporto HTML." :
                    "Seleziona un processo e scegli «Dettagli» per controllare firma, posizione e motivo della categoria.");
            }
            catch (OperationCanceledException) { Progress(0,"Scansione annullata. I risultati precedenti sono conservati."); }
            catch (Exception ex) { Progress(0, "Scansione incompleta. " + ex.Message); ShowError(ex); }
            finally
            {
                stop.Dispose();stop=null;periods.Enabled=true;start.Enabled=true;start.Symbol="play";start.Text="Avvia scansione";PageHeading();if(current==null){Display(null);intro.Invalidate();}
                UpdateManage();
                if (selected == 1) Safe(RefreshLog);
                if (closing) Close();
            }
        }
        void ShowError(Exception ex) { MessageBox.Show(this,ex.Message,App.Name,MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        void Safe(Action a) { try { a(); } catch(Exception ex) { ShowError(ex); } }
        static void Open(string file)
        {
            if (!File.Exists(file) && !Directory.Exists(file)) throw new FileNotFoundException("Rapporto non trovato nella cartella locale.");
            using (Process.Start(new ProcessStartInfo(file) { UseShellExecute = true })) { }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { CloseTemperatures(); tip.Dispose(); foreach(var f in fonts.Values) f.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
