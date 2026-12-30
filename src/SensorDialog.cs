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
            using(var help=MakeSensorDialog(SensorSetup.State(),SensorSetup.Admin(),SensorSession.Active,AutomaticSensors.RunningPid()>0))
                help.ShowDialog(this);
        }

        void ReadAgain()
        {
            ThermalFeed.Refresh();
            if(watching==null) ToggleTemperatures();
            watchStarted=DateTime.UtcNow;
            ShowTemperatures(thermalLog.Snapshot());
        }

        internal Form MakeSensorDialog(DriverState state,bool admin,bool connected,bool automatic=false)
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
            EventHandler recheck=delegate {
                Safe(delegate { ReadAgain(); journal.Add("Sensori","Richiesta una nuova rilevazione delle temperature.",""); help.Close(); });
            };
            var retry=ButtonOn(box,"Rileva di nuovo",ActionStyle.Normal,null,recheck);
            Place(retry,308,113,167,40);
            var site=ButtonOn(box,"Sito PawnIO",ActionStyle.Normal,null,delegate {
                Safe(delegate { using(Process.Start(new ProcessStartInfo("https://pawnio.eu/"){UseShellExecute=true})){} });
            });
            Place(site,487,113,135,40);
            var serviceBox=new PanelEx(true);
            help.Controls.Add(serviceBox);
            Place(serviceBox,22,268,638,101);
            var serviceTitle=LabelOn(serviceBox,"Lettura automatica",11,UI.Accent,true);
            var serviceInfo=LabelOn(serviceBox,"",9.5f,Ink);
            var configure=ButtonOn(serviceBox,"",ActionStyle.Normal,null,delegate {});
            Place(serviceTitle,16,6,386,28); Place(serviceInfo,16,32,396,59);
            Place(configure,418,29,204,42);
            Place(LabelOn(help,"«n.d.» indica una lettura assente. Dial AI EX controlla anche le zone ACPI identificate, le fonti WMI disponibili e i sensori condivisi con HWiNFO Gadget.",9.5f,Muted),24,372,634,50);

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
                bool ready=automatic && !connected && state!=DriverState.Missing;
                retry.Visible=!ready;
                configure.Text=automatic?"Gestisci nelle app":"Installa servizio";
                configure.Kind=!automatic && state==DriverState.Running ? ActionStyle.Primary : ActionStyle.Normal;
                action.Kind=configure.Kind==ActionStyle.Primary ? ActionStyle.Normal : ActionStyle.Primary;
                configure.Enabled=automatic || state==DriverState.Running;
                serviceTitle.Text=automatic?"Servizio attivo":"Lettura automatica";
                serviceInfo.Text=automatic ? "Per rimuovere il servizio cerca «Dial AI EX - Sensori» o «Dial EX - Sensori» tra le app." :
                    state==DriverState.Running ? "Installa il servizio una volta per leggere le temperature a ogni apertura senza altre conferme." :
                    "Per attivare il servizio verifica prima che PawnIO sia installato e attivo.";
                if(connected)
                {
                    heading.Text="Lettore collegato";
                    body.Text="Le scansioni e i grafici usano il lettore autorizzato. Puoi scollegarlo in qualsiasi momento. Quando chiudi Dial AI EX il lettore si arresta e PawnIO rimane installato.";
                    action.Text="Scollega lettore";
                }
                else if(state==DriverState.Missing)
                {
                    heading.Text="Attiva il supporto hardware";
                    body.Text="Il driver facoltativo PawnIO "+SensorSetup.Version+" è incluso. L’installazione richiede un amministratore e vale per tutto il PC. Se i sensori sono già visibili puoi saltare questo passaggio.";
                    action.Text="Installa PawnIO";
                }
                else if(ready)
                {
                    heading.Text="Temperature automatiche a ogni apertura";
                    body.Text="Dial AI EX legge CPU e scheda madre dal servizio locale. La GPU viene letta direttamente dall’app. Il pulsante Pausa sospende il grafico e le scansioni raccolgono le proprie misure.";
                    action.Text="Rileva di nuovo";
                }
                else if(admin)
                {
                    heading.Text="Accesso amministratore già disponibile";
                    body.Text=state==DriverState.Stopped ? "Il driver risulta inattivo. Se lo hai appena installato, ricontrollalo dopo il riavvio di Windows." :
                        "Dial AI EX sta già usando i privilegi della sessione. Le letture disponibili dipendono dal modello e dal firmware. Controlla la tabella delle singole sonde.";
                    action.Text="Controlla stato driver";
                }
                else
                {
                    heading.Text="Lettura per una sola sessione";
                    body.Text=(state==DriverState.Stopped ? "Il driver risulta inattivo. Potrebbe servire un riavvio di Windows. " :
                        "Windows può richiedere privilegi aggiuntivi per alcuni sensori. ")+
                        "Il lettore separato rimane attivo per questa sessione. I comandi sui processi mantengono i permessi normali.";
                    action.Text="Autorizza lettore";
                }
                action.Enabled=retry.Enabled=done.Enabled=site.Enabled=notices.Enabled=true;
            };
            update();
            EventHandler change=async delegate(object sender,EventArgs args)
            {
                if(busy) return;
                bool service=sender==configure;
                if(service && automatic)
                {
                    Safe(delegate { using(Process.Start(new ProcessStartInfo("ms-settings:appsfeatures"){UseShellExecute=true})){} });
                    return;
                }
                if(!service && automatic && !connected && state!=DriverState.Missing)
                {
                    recheck(sender,args);
                    return;
                }
                if(!service && connected)
                {
                    SensorSession.Close();
                    Safe(delegate { ReadAgain(); journal.Add("Sensori","Lettore autorizzato scollegato.",""); });
                    help.Close();
                    return;
                }
                bool setup=state==DriverState.Missing;
                if(!service && !setup && admin) { state=SensorSetup.State(); update(); return; }
                if(service && MessageBox.Show(help,
                    "Installare «Dial AI EX - Sensori» per tutti gli utenti del PC?\r\n\r\n"+
                    "Windows richiederà una conferma. Il servizio si avvia con Windows e legge CPU e scheda madre solo su richiesta locale. Rimane installato anche se rimuovi Dial AI EX. Puoi disinstallarlo separatamente da Impostazioni → App.",
                    "Lettura automatica",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
                if(setup && MessageBox.Show(help,
                    "Installare il driver firmato PawnIO "+SensorSetup.Version+" per tutto il PC?\r\n\r\n"+
                    "Verifica l’editore namazso.eu nella finestra di Windows. Usa l’edizione standard firmata. Il driver può essere usato anche da altri programmi e rimane dopo la rimozione di Dial AI EX. Si disinstalla da Impostazioni → App.",
                    "Installazione facoltativa",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
                busy=true;
                configure.Enabled=action.Enabled=retry.Enabled=done.Enabled=site.Enabled=notices.Enabled=false;
                action.Text="Attendi conferma…";
                string error=null;
                bool leave=false;
                try
                {
                    journal.Add("Sensori",service?"Richiesta installazione del servizio per le temperature.":setup?"Richiesta installazione di PawnIO "+SensorSetup.Version+".":"Richiesta autorizzazione del lettore per questa sessione.","");
                    if(service)
                    {
                        int exit=await Task.Run(()=>SensorSetup.InstallService());
                        automatic=AutomaticSensors.RunningPid()>0;
                        journal.Add("Sensori","Installazione servizio terminata con codice "+exit+". Servizio "+(automatic?"attivo.":"non attivo."),"");
                        if(automatic)
                        {
                            SensorSession.Close();
                            ReadAgain(); leave=true;
                        }
                        else error=exit==3010?"Riavvia Windows per completare l’installazione.":"Servizio non attivo. Codice di Windows Installer "+exit+".";
                    }
                    else if(setup)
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
                    automatic=AutomaticSensors.RunningPid()>0;
                    state=SensorSetup.State();
                    if(!help.IsDisposed) update();
                }
                if(error!=null && !help.IsDisposed)
                {
                    Safe(delegate {journal.Add("Sensori",service?"Attivazione del servizio non confermata.":setup?"Installazione di PawnIO non confermata.":"Collegamento del lettore non completato.","");});
                    MessageBox.Show(help,error,App.Name,MessageBoxButtons.OK,MessageBoxIcon.Information);
                }
                if(leave && !help.IsDisposed) help.Close();
            };
            action.Click+=change;
            configure.Click+=change;
            return help;
        }
    }
}
