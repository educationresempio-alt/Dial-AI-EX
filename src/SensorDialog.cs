using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DialEX
{
    internal sealed partial class MainWindow
    {
        void SensorHelp()
        {
            using(var help=MakeSensorDialog(SensorSetup.State(),SensorSetup.Admin(),SensorSession.Active))
                help.ShowDialog(this);
        }

        void ReadAgain()
        {
            ThermalFeed.Refresh();
            if(watching==null) ToggleTemperatures();
            watchStarted=DateTime.UtcNow;
            ShowTemperatures(thermalLog.Snapshot());
        }

        internal Form MakeSensorDialog(DriverState state,bool admin,bool connected)
        {
            var help=new Form { Text="Configura sensori · "+App.Name, Font=Font, FormBorderStyle=FormBorderStyle.FixedDialog,
                MinimizeBox=false, MaximizeBox=false, ShowInTaskbar=false, StartPosition=FormStartPosition.CenterParent,
                ClientSize=new Size(S(682),S(497)), AutoScaleMode=AutoScaleMode.None, BackColor=UI.Canvas };
            UI.Dark(help);
            Place(LabelOn(help,"Sensori di CPU e scheda madre",16,Ink,true),22,12,644,38);
            var info=LabelOn(help,"",10,UI.Cyan,true);
            Place(info,24,51,636,27);
            var box=new PanelEx(true);
            help.Controls.Add(box);
            Place(box,22,88,638,168);
            var heading=LabelOn(box,"",12,Ink,true);
            var body=LabelOn(box,"",10,Ink);
            Place(heading,16,8,601,29); Place(body,16,36,603,73);
            var action=ButtonOn(box,"",ActionStyle.Primary,null,delegate {});
            Place(action,16,113,278,40);
            var retry=ButtonOn(box,"Rileva di nuovo",ActionStyle.Normal,null,delegate {
                Safe(delegate { ReadAgain(); journal.Add("Sensori","Richiesta una nuova rilevazione delle temperature.",""); help.Close(); });
            });
            Place(retry,308,113,167,40);
            var site=ButtonOn(box,"Sito PawnIO",ActionStyle.Normal,null,delegate {
                Safe(delegate { using(Process.Start(new ProcessStartInfo("https://pawnio.eu/"){UseShellExecute=true})){} });
            });
            Place(site,487,113,135,40);
            Place(LabelOn(help,"Altre fonti disponibili",11,Ink,true),24,264,634,31);
            Place(LabelOn(help,"Dial EX cerca anche i valori di LibreHardwareMonitor e OpenHardwareMonitor via WMI, le zone ACPI identificate e i sensori condivisi da HWiNFO Gadget. Se usi HWiNFO, abilita CPU Package e System nella scheda Gadget e premi «Rileva di nuovo».",9.5f,Ink),24,294,632,72);
            Place(LabelOn(help,"«n.d.» indica una lettura assente. I sensori senza nome, del chipset o dei regolatori di tensione restano separati dalla temperatura della scheda madre.",9.5f,Muted),24,368,634,54);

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
            Place(notices,22,434,190,42);
            var done=ButtonOn(help,"Chiudi",ActionStyle.Normal,null,delegate { help.Close(); });
            Place(done,531,434,129,42);
            help.CancelButton=done;
            bool busy=false;
            help.FormClosing+=delegate(object sender,FormClosingEventArgs e) {
                if(busy && e.CloseReason==CloseReason.UserClosing) e.Cancel=true;
            };
            Action update=delegate {
                info.Text=SensorSetup.Describe(state)+"   ·   "+(connected?"Lettore autorizzato":admin?"Sessione amministratore":"Sessione standard");
                if(connected)
                {
                    heading.Text="Lettore collegato";
                    body.Text="Le scansioni e i grafici usano il lettore autorizzato. Puoi scollegarlo in qualsiasi momento. Quando chiudi Dial EX il lettore si arresta e PawnIO rimane installato.";
                    action.Text="Scollega lettore";
                }
                else if(state==DriverState.Missing)
                {
                    heading.Text="Attiva il supporto hardware";
                    body.Text="Il driver facoltativo PawnIO "+SensorSetup.Version+" è incluso. L’installazione richiede un amministratore e vale per tutto il PC. Se i sensori sono già visibili puoi saltare questo passaggio.";
                    action.Text="Installa PawnIO";
                }
                else if(admin)
                {
                    heading.Text="Accesso amministratore già disponibile";
                    body.Text=state==DriverState.Stopped ? "Il driver risulta inattivo. Se lo hai appena installato, ricontrollalo dopo il riavvio di Windows." :
                        "Dial EX sta già usando i privilegi della sessione. Le letture disponibili dipendono dal modello e dal firmware. Controlla la tabella delle singole sonde.";
                    action.Text="Controlla stato driver";
                }
                else
                {
                    heading.Text="Autorizza solo il lettore delle temperature";
                    body.Text=(state==DriverState.Stopped ? "Il driver risulta inattivo. Potrebbe servire un riavvio di Windows. " :
                        "Windows può richiedere privilegi aggiuntivi per alcuni sensori. ")+
                        "Il lettore separato rimane attivo per questa sessione. I comandi sui processi mantengono i permessi normali.";
                    action.Text="Autorizza lettore";
                }
                action.Enabled=retry.Enabled=done.Enabled=site.Enabled=notices.Enabled=true;
            };
            update();
            action.Click+=async delegate
            {
                if(busy) return;
                if(connected)
                {
                    SensorSession.Close();
                    Safe(delegate { ReadAgain(); journal.Add("Sensori","Lettore autorizzato scollegato.",""); });
                    help.Close();
                    return;
                }
                bool setup=state==DriverState.Missing;
                if(!setup && admin) { state=SensorSetup.State(); update(); return; }
                if(setup && MessageBox.Show(help,
                    "Installare il driver firmato PawnIO "+SensorSetup.Version+" per tutto il PC?\r\n\r\n"+
                    "Verifica l’editore namazso.eu nella finestra di Windows. Usa l’edizione standard firmata. Il driver può essere usato anche da altri programmi e rimane dopo la rimozione di Dial EX. Si disinstalla da Impostazioni → App.",
                    "Installazione facoltativa",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
                busy=true;
                action.Enabled=retry.Enabled=done.Enabled=site.Enabled=notices.Enabled=false;
                action.Text="Attendi conferma…";
                string error=null;
                bool leave=false;
                try
                {
                    journal.Add("Sensori",setup?"Richiesta installazione di PawnIO "+SensorSetup.Version+".":"Richiesta autorizzazione del lettore per questa sessione.","");
                    if(setup)
                    {
                        int exit=await Task.Run(()=>SensorSetup.Install());
                        state=SensorSetup.State();
                        journal.Add("Sensori","Installer PawnIO terminato con codice "+exit+". "+SensorSetup.Describe(state)+".","");
                        if(state!=DriverState.Running)
                            error="Installazione non confermata. "+SensorSetup.Describe(state)+". Verifica l’esito dell’installer e le indicazioni di Windows.";
                        ThermalFeed.Refresh();
                        if(admin && state==DriverState.Running) { ReadAgain(); leave=true; }
                    }
                    else
                    {
                        await Task.Run((Action)SensorSession.Open);
                        connected=SensorSession.Active;
                        journal.Add("Sensori","Lettore delle temperature collegato per la sessione.","");
                        ReadAgain(); leave=true;
                    }
                }
                catch(Win32Exception ex) { error=ex.NativeErrorCode==1223 ? "Autorizzazione annullata. Le letture standard restano disponibili." : ex.Message; }
                catch(Exception ex) { error=ex.GetBaseException().Message; }
                finally
                {
                    busy=false;
                    connected=SensorSession.Active;
                    state=SensorSetup.State();
                    if(!help.IsDisposed) update();
                }
                if(error!=null && !help.IsDisposed)
                {
                    Safe(delegate {journal.Add("Sensori",setup?"Installazione di PawnIO non confermata.":"Collegamento del lettore non completato.","");});
                    MessageBox.Show(help,error,App.Name,MessageBoxButtons.OK,MessageBoxIcon.Information);
                }
                if(leave && !help.IsDisposed) help.Close();
            };
            return help;
        }
    }
}
