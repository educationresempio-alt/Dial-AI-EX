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

namespace ScopriEX
{
    internal sealed partial class MainWindow : Form
    {
        static readonly Color Ink = Color.FromArgb(21, 43, 65), Muted = Color.FromArgb(77, 100, 122);
        static readonly Color Jade = Color.FromArgb(8, 118, 101), Mist = Color.FromArgb(241, 245, 248);
        static readonly Color Edge = Color.FromArgb(222, 230, 237), White = Color.White;
        static readonly Color Amber = Color.FromArgb(166, 75, 12);
        readonly Journal journal;
        readonly float scale;
        readonly Panel head = new Panel(), nav = new Panel(), body = new Panel(), rail = new Panel(), fill = new Panel();
        readonly Panel[] pages = { new Panel(), new Panel(), new Panel(), new Panel() };
        readonly Button[] tabs = new Button[4];
        readonly Label[] measures = new Label[4], hints = new Label[4];
        readonly Panel[] cards = new Panel[4];
        readonly ToolTip tip = new ToolTip();
        readonly ComboBox duration = new ComboBox(), kind = new ComboBox();
        readonly TextBox note = new TextBox();
        readonly CheckBox otherOnly = new CheckBox();
        Button start, openReport, addNote, showHistory, openFolder, manage;
        Label status, resultTitle, resultText, compare, context, noteLink, emptyTitle, emptyText, title, caption;
        readonly Label[] numbers = new Label[3], stepNames = new Label[3], stepDetails = new Label[3];
        Panel resultBox, empty;
        DataGridView processes, logGrid, history;
        List<Report> saved;
        Report current;
        CancellationTokenSource stop;
        int selected, percent;
        bool closing;
        readonly List<Font> fonts = new List<Font>();
        int S(int v) { return (int)Math.Round(scale * v); }
        Font Face(float size, bool bold)
        {
            var f = new Font("Segoe UI",size,bold ? FontStyle.Bold : FontStyle.Regular,GraphicsUnit.Point);
            fonts.Add(f);
            return f;
        }
        void Place(Control c, int x, int y, int w, int h)
        {
            c.SetBounds(S(x), S(y), Math.Max(0, S(w)), Math.Max(0, S(h)));
        }
        Label LabelOn(Control parent, string text, float size, Color color, bool bold = false)
        {
            var l = new Label { Text = text, AutoEllipsis = true, ForeColor = color, BackColor = Color.Transparent,
                Font = Face(size,bold), UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
            parent.Controls.Add(l);
            return l;
        }
        Button ButtonOn(Control parent, string text, Color bg, Color fg, EventHandler click)
        {
            var b = new Button { Text = text, Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = fg,
                UseVisualStyleBackColor = false, Font = Face(10,true) };
            b.FlatAppearance.BorderSize = 0;
            b.EnabledChanged += delegate
            {
                b.BackColor = b.Enabled ? bg : Edge;
                b.ForeColor = b.Enabled ? fg : Muted;
                b.Cursor = b.Enabled ? Cursors.Hand : Cursors.Default;
            };
            b.Click += click;
            parent.Controls.Add(b);
            return b;
        }
        DataGridView Grid(Panel parent, params string[] labels)
        {
            var g = new DataGridView { AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
                ReadOnly = true, BackgroundColor = White, BorderStyle = BorderStyle.None, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                RowHeadersVisible = false, GridColor = Edge, EnableHeadersVisualStyles = false, MultiSelect = false,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None, ColumnHeadersHeight = S(37),
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            g.RowTemplate.Height = S(34);
            g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(224,233,240),
                ForeColor = Ink, Font = Face(9,true), Padding = new Padding(S(7),0,0,0) };
            g.DefaultCellStyle = new DataGridViewCellStyle { ForeColor = Ink, BackColor = White, Font = Face(10,false),
                Padding = new Padding(S(7),S(3),S(6),S(3)), SelectionBackColor = Color.FromArgb(218,244,238), SelectionForeColor = Ink };
            foreach (var label in labels)
            {
                var parts = label.Split('|');
                g.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = parts[0], FillWeight = int.Parse(parts[1]),
                    SortMode = DataGridViewColumnSortMode.NotSortable, MinimumWidth = S(45) });
            }
            parent.Controls.Add(g);
            return g;
        }
        public MainWindow(Journal data)
        {
            journal = data;
            AutoScaleMode = AutoScaleMode.None;
            using (var g = CreateGraphics()) scale = g.DpiX / 96f;
            Text = App.Name;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Font = Face(10,false);
            DoubleBuffered = true;
            BackColor = Mist;
            StartPosition = FormStartPosition.CenterScreen;
            Size screen = Screen.FromControl(this).WorkingArea.Size;
            MinimumSize = new Size(S(835), S(620));
            ClientSize = new Size(Math.Min(S(1030), screen.Width - S(60)), Math.Min(S(748), screen.Height - S(85)));
            Controls.AddRange(new Control[]{ head, nav, body, status = new Label(), rail });
            status.ForeColor = Muted; status.BackColor = White; status.TextAlign = ContentAlignment.MiddleLeft;
            status.Padding = new Padding(S(22),0,0,0); status.AutoEllipsis = true;
            head.BackColor = Ink; nav.BackColor = White; rail.BackColor = Edge; rail.Controls.Add(fill); fill.BackColor = Jade;
            title = LabelOn(head,App.Name,18,White,true);
            caption = LabelOn(head,"Diagnosi locale di Windows   /   " + App.Version,9.5f,Color.FromArgb(193,213,229));
            head.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Color.FromArgb(74,222,193), S(3)))
                {
                    pen.LineJoin = LineJoin.Round;
                    e.Graphics.DrawLines(pen, new Point[] {new Point(S(22),S(48)), new Point(S(32),S(48)), new Point(S(38),S(32)),
                        new Point(S(46),S(61)), new Point(S(53),S(43)), new Point(S(59),S(48)), new Point(S(68),S(48))});
                }
            };
            duration.DropDownStyle = ComboBoxStyle.DropDownList; duration.Font = Face(11,false);
            duration.Items.AddRange(new object[] {"10 secondi","30 secondi","60 secondi","120 secondi"});
            duration.SelectedIndex = 1; duration.AccessibleName = "Durata della scansione";
            head.Controls.Add(duration);
            start = ButtonOn(head,"Avvia scansione", Color.FromArgb(101,231,201), Ink, RunScan);
            string[] names = {"Analisi", "Registro", "Cronologia", "Temperature"};
            for (int i=0;i<tabs.Length;i++)
            {
                int index = i;
                tabs[i] = ButtonOn(nav,names[i], White, Muted, delegate { Safe(() => SelectPage(index)); });
                body.Controls.Add(pages[i]);
            }
            openFolder = ButtonOn(nav, "Apri cartella locale", White, Jade, delegate { Safe(() => Open(journal.Root)); });
            MakePages();
            MakeTemperatures();
            Resize += delegate { LayoutAll(); };
            FormClosing += delegate(object sender,FormClosingEventArgs e)
            {
                if (stop != null) { closing = true; stop.Cancel(); e.Cancel = true; }
            };
            Reload();
            SelectPage(0);
            Display(saved.FirstOrDefault());
            LayoutAll();
            status.Text = current == null ? "La scansione è in sola lettura. I dati restano su questo PC." :
                "Rapporto salvato. Avvia una nuova scansione per gestire i processi attivi.";
        }

        void MakePages()
        {
            var a = pages[0];
            string[] labels = { "CPU MEDIA", "ALTRI PROCESSI", "RAM DISPONIBILE", "DISCO PIÙ ATTIVO" };
            for (int i=0;i<4;i++)
            {
                var card = cards[i] = new Panel { BackColor = White };
                a.Controls.Add(card);
                var l = LabelOn(card,labels[i],8.5f,Muted,true);
                Place(l,15,9,175,20);
                measures[i] = LabelOn(card,"—",19,Ink,true);
                hints[i] = LabelOn(card,"",9,Muted);
            }
            resultBox = new Panel { BackColor = White }; a.Controls.Add(resultBox);
            resultTitle = LabelOn(resultBox,"",12,Ink,true);
            resultText = LabelOn(resultBox,"",10,Muted);
            openReport = ButtonOn(resultBox,"Rapporto HTML",Jade,White,delegate
            {
                Safe(delegate { if (current != null) Open(journal.HtmlPath(current)); });
            });
            context = LabelOn(a,"Uso della CPU",10,Ink,true);
            otherOnly.Text = "Solo altri processi"; otherOnly.ForeColor = Ink; otherOnly.Cursor = Cursors.Hand;
            otherOnly.CheckedChanged += delegate { ShowProcesses(); };
            a.Controls.Add(otherOnly);
            processes = Grid(a, "Processo|29","Origine|29","Istanze max|15","CPU media|14","Picco|13");
            manage = ButtonOn(a,"Termina processo…",Color.FromArgb(153,51,43),White,delegate { Safe(ManageProcess); });
            manage.Enabled = false;
            processes.SelectionChanged += delegate { UpdateManage(); };
            tip.SetToolTip(manage,"Scegli una singola istanza per chiedere la chiusura o terminarla con conferma.");
            compare = LabelOn(a,"",9,Muted);
            empty = new Panel { BackColor = White }; a.Controls.Add(empty);
            emptyTitle = LabelOn(empty,"Misura il PC mentre rallenta",19,Ink,true);
            emptyText = LabelOn(empty,"La scansione è in sola lettura. La chiusura di un processo richiede la tua conferma.",10.5f,Muted);
            string[] headings = {"Avvia la scansione", "Individua il carico", "Confronta prima e dopo"};
            string[] details = {
                "Per iniziare scegli 30 secondi e continua a usare il PC come al solito.",
                "Controlla CPU, memoria e dischi. Filtra la tabella per escludere ChatGPT, Codex e i loro processi.",
                "Seleziona un processo per gestirlo. Ripeti la prova per confrontare i risultati."
            };
            for(int i=0;i<3;i++)
            {
                numbers[i] = LabelOn(empty,"0"+(i+1),12,Jade,true);
                numbers[i].TextAlign = ContentAlignment.MiddleCenter;
                numbers[i].BackColor = Color.FromArgb(218,244,238);
                stepNames[i] = LabelOn(empty,headings[i],12,Ink,true);
                stepDetails[i] = LabelOn(empty,details[i],10,Muted);
            }
            empty.BringToFront();

            var b = pages[1];
            noteLink = LabelOn(b,"",9.5f,Muted);
            logGrid = Grid(b,"Data e ora|22","Tipo|17","Dettaglio|61");
            logGrid.Columns[2].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            logGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            b.Controls.Add(kind); kind.DropDownStyle = ComboBoxStyle.DropDownList; kind.AccessibleName = "Tipo di nota";
            kind.Items.AddRange(new object[]{"Intervento","Osservazione","Proposta","Ripristino"});
            kind.SelectedIndex = 0;
            b.Controls.Add(note); note.MaxLength = 2000; note.AccessibleName = "Descrizione della nota";
            note.TextChanged += delegate { addNote.Enabled = !string.IsNullOrWhiteSpace(note.Text); };
            addNote = ButtonOn(b,"Registra",Jade,White,delegate
            {
                Safe(delegate
                {
                    if (string.IsNullOrWhiteSpace(note.Text)) return;
                    journal.Add(kind.Text,note.Text.Trim(), current == null ? "" : current.Id);
                    note.Clear();
                    RefreshLog(); status.Text = "Voce salvata nel registro locale.";
                });
            });
            addNote.Enabled = false;
            history = Grid(pages[2],"Data e ora|23","Durata|11","CPU|11","Altri|11","Risultato|44");
            history.Columns[4].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            history.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            history.CellDoubleClick += delegate(object sender,DataGridViewCellEventArgs e) { if(e.RowIndex>=0) ViewSelected(); };
            showHistory = ButtonOn(pages[2],"Mostra analisi",Jade,White,delegate { ViewSelected(); });
        }

        void LayoutAll()
        {
            int w = (int)Math.Round(ClientSize.Width/scale), h = (int)Math.Round(ClientSize.Height/scale);
            Place(head,0,0,w,92);
            Place(title,82,13,w-445,39); Place(caption,84,51,w-445,25);
            Place(duration,w-342,33,133,33); Place(start,w-192,24,168,45);
            Place(nav,0,92,w,49);
            for (int i=0;i<tabs.Length;i++) Place(tabs[i],16+127*i,5,121,39);
            Place(openFolder,w-209,5,187,39);
            Place(body,22,157,w-44,h-211);
            Place(rail,0,h-40,w,3); Place(fill,0,0,(int)(w*percent/100d),3);
            Place(status,0,h-37,w,37);
            int width = w-44, height=h-211;
            foreach (var p in pages) Place(p,0,0,width,height);
            int size = (width-36)/4;
            for (int i=0;i<4;i++)
            {
                Place(cards[i],i*(size+12),0,i==3 ? width-i*(size+12) : size,102);
                Place(measures[i],14,28,size-22,39); Place(hints[i],15,67,size-21,26);
            }
            Place(resultBox,0,114,width,96);
            Place(resultTitle,15,7,width-194,29); Place(resultText,15,35,width-194,53);
            Place(openReport,width-163,27,146,42);
            Place(context,0,217,width-368,34); Place(otherOnly,width-354,217,165,34);
            Place(manage,width-184,216,184,36);
            Place(processes,0,259,width,height-294); Place(compare,0,height-32,width,32);
            Place(empty,0,0,width,height); Place(emptyTitle,34,21,width-68,44); Place(emptyText,36,64,width-72,30);
            int gap = Math.Min(99, (height-116)/3);
            for(int i=0;i<3;i++)
            {
                int y = 110+gap*i;
                Place(numbers[i],38,y+8,46,46);
                Place(stepNames[i],103,y,width-139,27);
                Place(stepDetails[i],104,y+26,width-140,38);
            }
            Place(noteLink,0,0,width,27);
            Place(kind,0,40,153,29); Place(note,166,40,width-302,29); Place(addNote,width-124,34,124,37);
            Place(logGrid,0,87,width,height-87);
            Place(history,0,0,width,height-59); Place(showHistory,width-170,height-45,170,41);
            LayoutTemperatures(width,height);
        }

        void SelectPage(int n)
        {
            selected = n;
            for(int i=0;i<tabs.Length;i++)
            {
                tabs[i].BackColor = n==i ? Color.FromArgb(218,244,238) : White;
                tabs[i].ForeColor = n==i ? Jade : Muted;
                pages[i].Visible = n==i;
            }
            if (n == 1) RefreshLog();
            if (n == 3) OpenTemperatures();
        }

        void RefreshLog()
        {
            logGrid.Rows.Clear();
            foreach (var item in journal.Recent(300))
            {
                int row = logGrid.Rows.Add(App.Local(item.When), item.Kind, item.Text);
                logGrid.Rows[row].Cells[2].ToolTipText = item.Origin + (string.IsNullOrEmpty(item.Scan) ? "" : " · " + item.Scan);
            }
            logGrid.ClearSelection();
            noteLink.Text = current == null ? "Descrivi l’intervento o l’osservazione. Le note rimangono su questo PC." :
                "Nuova nota per la scansione del " + App.Local(current.Started) + "   ·   Il registro mostra le 300 voci più recenti.";
        }
        void Reload()
        {
            saved = journal.History(100);
            history.Rows.Clear();
            foreach (var r in saved)
                history.Rows.Add(App.Local(r.Started), r.Seconds.ToString("0.#") + " s", App.Pc(r.Cpu), App.Pc(r.Other), r.Finding);
            showHistory.Enabled = saved.Count > 0;
        }
        void ViewSelected()
        {
            if (history.CurrentRow == null) return;
            var old = saved[history.CurrentRow.Index];
            Display(liveReport != null && old.Id == liveReport.Id ? liveReport : old);
            SelectPage(0);
            if (stop == null) status.Text = current == liveReport ? "Seleziona un processo per gestirlo." :
                "Rapporto salvato. Avvia una nuova scansione per gestire i processi attivi.";
        }
        void Display(Report r)
        {
            current = r;
            foreach (Control c in pages[0].Controls)
                if (c != empty) c.Visible = r != null;
            empty.Visible = r==null;
            if (r==null) return;
            measures[0].Text = App.Pc(r.Cpu); measures[0].ForeColor = r.Cpu >= 85 ? Amber : Jade;
            measures[1].Text = App.Pc(r.Other); measures[2].Text = App.Gb(r.Free); measures[3].Text = App.Pc(r.Disk);
            hints[0].Text = "Picco " + App.Pc(r.Peak); hints[1].Text = "CPU esclusi agenti ed EX";
            hints[2].Text = "Minimo su " + App.Gb(r.Memory);
            hints[3].Text = r.Drives.Count==0 ? "Nessun dato" : "Media · disco " + r.Drives[0].Name;
            resultTitle.Text = r.Finding;
            resultText.Text = r.Actions.FirstOrDefault() ?? "Apri il rapporto per i dettagli.";
            tip.SetToolTip(resultText,string.Join("\n", r.Actions.Concat(r.Warnings)));
            tip.SetToolTip(resultTitle,r.Finding);
            context.Text = "Processi   /   " + App.Local(r.Started) + "   ·   " + r.Seconds.ToString("0.#") + " s";
            int index = saved.FindIndex(v => v.Id == r.Id);
            compare.Text = r.Compare(index >= 0 && index+1 < saved.Count ? saved[index+1] : null);
            tip.SetToolTip(compare,compare.Text);
            ShowProcesses();
        }
        void ShowProcesses()
        {
            processes.Rows.Clear();
            if (current == null) return;
            foreach (var p in current.Processes.Where(t => !otherOnly.Checked || t.Group == App.Other))
            {
                int row = processes.Rows.Add(p.Name, p.Group, p.MaxCount, App.Pc(p.Mean), App.Pc(p.Peak));
                processes.Rows[row].Tag = p;
                if (p.Mean >= 20) processes.Rows[row].Cells[3].Style.ForeColor = Amber;
            }
            processes.ClearSelection();
            UpdateManage();
        }

        void Progress(int value, string message)
        {
            percent = value;
            fill.Width = (int)(rail.ClientSize.Width * value / 100d);
            status.Text = message;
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
            int seconds = new int[] {10,30,60,120}[duration.SelectedIndex];
            stop = new CancellationTokenSource();
            liveReport = null;
            UpdateManage();
            var token = stop.Token;
            start.Text = "Annulla"; duration.Enabled = false;
            var progress = new Progress<Tuple<int,string>>(v => { if(stop != null) Progress(v.Item1,v.Item2); });
            var channel = (IProgress<Tuple<int,string>>)progress;
            try
            {
                var report = await Task.Run(() => journal.Scan(seconds, token, (n, msg) => channel.Report(Tuple.Create(n,msg))));
                bool monitoring = selected == 3;
                ShowFresh(report);
                if (monitoring) SelectPage(3);
                Progress(100, report.Warnings.Count > 0 ? "Scansione completata con avvisi. Consulta il rapporto HTML." :
                    "Seleziona una riga e scegli «Termina processo…» per controllare le singole istanze.");
            }
            catch (OperationCanceledException) { Progress(0,"Scansione annullata. I risultati precedenti sono conservati."); }
            catch (Exception ex) { Progress(0, "Scansione incompleta. " + ex.Message); ShowError(ex); }
            finally
            {
                stop.Dispose(); stop = null; duration.Enabled = true; start.Enabled = true; start.Text = "Avvia scansione";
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
            if (disposing) { CloseTemperatures(); tip.Dispose(); foreach(var f in fonts) f.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
