using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DialEX
{
    internal sealed partial class MainWindow
    {
        Report liveReport;

        Work Chosen()
        {
            if (stop != null || liveReport == null || liveReport != current || processes.SelectedRows.Count != 1) return null;
            return processes.SelectedRows[0].Tag as Work;
        }
        void UpdateManage()
        {
            inspect.Enabled=processes.SelectedRows.Count==1 && processes.SelectedRows[0].Tag is Work;
            Work row = Chosen();
            bool canInspect = row != null && row.Live.Any(x => x.Scan == liveReport.Id && !x.Ended);
            manage.Enabled = canInspect;
            if (stop != null || current == null || processes.SelectedRows.Count != 1) return;
            if (current != liveReport)
                status.Text = "Rapporto salvato. Avvia una nuova scansione per gestire i processi attivi.";
            else if (!canInspect)
                status.Text = "Nessuna istanza attiva con carico misurato alla fine di questa scansione.";
            else
                status.Text = "Scegli «Dettagli» per verificare " + row.Name + " o «Termina processo…» per gestire le singole istanze.";
        }
        void ManageProcess()
        {
            var row = Chosen();
            if (row == null) return;
            using (var dialog = new ProcessDialog(this,row))
            {
                dialog.ShowDialog(this);
                UpdateManage();
                if (dialog.Outcome != null) status.Text = dialog.Outcome;
            }
        }

        internal sealed class ProcessDialog : Form
        {
            readonly MainWindow main;
#if EX_TESTS
            internal Func<Instance,bool,bool> TestConfirmation;
#endif
            readonly DataGridView list;
            readonly CheckBox unlock;
            readonly Button closeApp, force, done;
            readonly Label state;
            internal string Outcome { get; private set; }

            internal ProcessDialog(MainWindow owner, Work row)
            {
                main = owner;
                Text = "Gestisci processo · " + App.Name;
                Font = owner.Font;
                BackColor = UI.Canvas;
                UI.Dark(this);
                AutoScaleMode = AutoScaleMode.None;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MinimizeBox = MaximizeBox = ShowInTaskbar = false;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(owner.S(752),owner.S(480));
                var pane = new PanelEx { Dock = DockStyle.Fill };
                Controls.Add(pane);
                var title = owner.LabelOn(pane,row.Name,16,Ink,true);
                owner.Place(title,57,12,675,38);
                pane.Paint+=delegate(object s,PaintEventArgs a)
                {
                    UI.Glyph(a.Graphics,"apps",owner.S(23),owner.S(19),owner.S(25),UI.Accent);
                };
                var origin = owner.LabelOn(pane,row.Group + "   ·   Scegli una sola istanza. Le percentuali si riferiscono alla scansione.",10,Muted);
                owner.Place(origin,23,51,709,28);
                list = owner.Grid(pane,"PID|15","Ora di avvio|31","CPU media|17","Ultimo intervallo|23","Stato|17");
                list.AccessibleName = "Istanze misurate";
                owner.Place(list,22,89,708,166);
                foreach (var t in row.Live.OrderByDescending(x=>x.Mean))
                {
                    if (owner.liveReport == null || t.Scan != owner.liveReport.Id) continue;
                    string status = t.Ended ? "Terminato" : ProcessControl.Block(t)!=null || ProcessControl.ExtraProtection(t) ? "Protetto" : "Da verificare";
                    int i = list.Rows.Add(t.Id,DateTime.FromFileTime(t.Born).ToString("dd/MM/yyyy HH:mm:ss"),App.Pc(t.Mean),App.Pc(t.Last),status);
                    list.Rows[i].Tag = t;
                }
                state = owner.LabelOn(pane,"",10,Ink,true);
                owner.Place(state,23,259,706,42);
                unlock = new SwitchBox { Text = "Autorizzo la chiusura di questa singola istanza di Blender o degli agenti.",
                    ForeColor = Amber, Cursor = Cursors.Hand, Visible = false };
                owner.Place(unlock,23,302,710,29);
                pane.Controls.Add(unlock);
                var message = owner.LabelOn(pane,
                    "«Chiedi chiusura» permette all’app di chiedere il salvataggio. «Termina processo» interrompe subito l’istanza e può causare la perdita del lavoro non salvato.",10,Muted);
                owner.Place(message,23,334,709,60);
                done = owner.ButtonOn(pane,"Indietro",ActionStyle.Normal,null,delegate { Close(); });
                owner.Place(done,22,413,122,44);
                closeApp = owner.ButtonOn(pane,"Chiedi chiusura",ActionStyle.Primary,null,delegate { Request(false); });
                owner.Place(closeApp,336,413,183,44);
                force = owner.ButtonOn(pane,"Termina processo",ActionStyle.Danger,"stop",delegate { Request(true); });
                owner.Place(force,531,413,199,44);
                CancelButton = done;
                closeApp.Enabled = force.Enabled = false;
                list.SelectionChanged += delegate { unlock.Checked = false; RefreshState(); };
                unlock.CheckedChanged += delegate { RefreshState(); };
                Shown += delegate
                {
                    list.ClearSelection();
                    if (list.Rows.Count == 1) list.Rows[0].Selected = true;
                    RefreshState();
                };
            }

            Instance Selected()
            {
                return list.SelectedRows.Count == 1 ? list.SelectedRows[0].Tag as Instance : null;
            }
            void RefreshState()
            {
                var item = Selected();
                force.Enabled = closeApp.Enabled = false;
                unlock.Visible = false;
                state.ForeColor = Ink;
                if (item == null)
                {
                    state.Text = "Seleziona un PID per verificare se è ancora attivo.";
                    return;
                }
                bool hasWindow;
                string reason = ProcessControl.Inspect(item,out hasWindow);
                var cell = list.SelectedRows[0].Cells[4];
                if (reason != null)
                {
                    cell.Value = item.Ended ? "Terminato" : "Bloccato";
                    state.Text = reason;
                    return;
                }
                unlock.Visible = ProcessControl.ExtraProtection(item);
                if (ProcessControl.ExtraProtection(item) && !unlock.Checked)
                {
                    cell.Value = "Protetto";
                    state.ForeColor = Amber;
                    state.Text = "Protezione attiva. Chiudendo questo processo potresti interrompere un lavoro in corso.";
                    return;
                }
                cell.Value = "Attivo";
                closeApp.Enabled = hasWindow;
                force.Enabled = true;
                state.Text = hasWindow ? "Istanza verificata. Se possibile, chiedi prima la chiusura." :
                    "Istanza verificata. Nessuna finestra disponibile per la chiusura normale.";
            }

            bool Confirm(Instance item, bool hard)
            {
#if EX_TESTS
                if (TestConfirmation != null) return TestConfirmation(item,hard);
#endif
                string text = (hard ? "Terminare forzatamente questa istanza?" : "Chiedere la chiusura di questa istanza?")
                    + "\r\n\r\n" + item.Identity + "\r\nCPU media " + App.Pc(item.Mean) + " · ultimo intervallo " + App.Pc(item.Last)
                    + (hard ? "\r\n\r\nIl lavoro non salvato potrebbe andare perso. L’operazione è irreversibile." :
                        "\r\n\r\nL’app potrebbe chiederti di salvare il lavoro. Non seguirà alcuna chiusura forzata.");
                return MessageBox.Show(this,text,hard ? "Conferma terminazione" : "Conferma chiusura",
                    MessageBoxButtons.YesNo,hard ? MessageBoxIcon.Warning : MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            }
            void Request(bool hard)
            {
                var item = Selected();
                if (item == null || main.liveReport == null || main.liveReport.Id != item.Scan || main.stop != null) return;
                bool allowed = unlock.Checked;
                force.Enabled = closeApp.Enabled = false;
                try
                {
                    string result = ProcessControl.Execute(main.journal,item,hard,allowed,() => Confirm(item,hard));
                    Outcome = item.Name + " · PID " + item.Id + " · " + result;
                }
                catch (Exception ex) { Outcome = "Controlla il registro. " + ex.Message; }
                unlock.Checked = false;
                RefreshState();
                state.Text = Outcome;
            }
        }
    }
}
