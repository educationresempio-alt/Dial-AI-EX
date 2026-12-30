using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace DialEX
{
    internal static class ProcessControl
    {
        const uint Query = 0x1000, Synchronize = 0x100000, Terminate = 1, TokenQuery = 8;
        const uint Signaled = 0, Timeout = 258;
        static readonly HashSet<string> Excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "System","Idle","Registry","Memory Compression","smss","csrss","wininit","services","lsass","winlogon",
            "svchost","dwm","sihost","explorer","conhost","fontdrvhost","taskhostw","WmiPrvSE","RuntimeBroker",
            "ShellExperienceHost","StartMenuExperienceHost","SearchHost","SecurityHealthSystray","MsMpEng",
            "NisSrv","MsSense","MpDefenderCoreService","rustdesk","RemoteDesktopCompanion","Scopri-Rallentamento-EX",
            "Dial-EX","Dial EX","Dial-AI-EX","Dial AI EX","DialEXSensors"
        };

        internal static bool ExtraProtection(Instance item)
        {
            return item.FromAgent || item.Name.Equals("blender",StringComparison.OrdinalIgnoreCase)
                || item.Name.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase)
                || item.Name.StartsWith("codex",StringComparison.OrdinalIgnoreCase);
        }
        internal static string Block(Instance item)
        {
            if (item == null || item.Born <= 0 || item.Id <= 4) return "Processo di sistema o identità incompleta.";
            if (item.Ended) return "Processo già terminato.";
            if (item.Group == App.Self || item.Name.Equals("Dial-AI-EX",StringComparison.OrdinalIgnoreCase))
                return "Dial AI EX protegge la diagnostica. Per chiudere l’app usa la X della finestra.";
            if (Excluded.Contains(item.Name))
                return "Processo protetto. Chiusura non disponibile.";
            using (var me = Process.GetCurrentProcess())
                if (item.Id == me.Id) return "Dial AI EX è protetto.";
            return null;
        }

        // Every destructive operation uses the same kernel handle whose creation time we checked.
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern SafeProcessHandle OpenProcess(uint rights, bool inherit, int id);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool GetProcessTimes(SafeProcessHandle process,out long created,out long exited,out long kernel,out long user);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool QueryFullProcessImageName(SafeProcessHandle process,uint flags,StringBuilder name,ref int length);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool IsProcessCritical(SafeProcessHandle process,out bool critical);
        [DllImport("advapi32.dll",SetLastError=true)]
        static extern bool OpenProcessToken(SafeProcessHandle process,uint access,out SafeAccessTokenHandle token);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern uint WaitForSingleObject(SafeProcessHandle process,uint milliseconds);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool TerminateProcess(SafeProcessHandle process,uint code);

        // Read-only inventory. Do not request termination rights or elevate permissions.
        internal static string ImagePath(Proc item)
        {
            if(item.Id<=4 || item.Born<=0)return null;
            using(var h=OpenProcess(Query,false,item.Id))
            {
                long born,ended,kernel,user;
                if(h.IsInvalid || !GetProcessTimes(h,out born,out ended,out kernel,out user) ||
                    born!=item.Born || ended!=0)return null;
                int length=32768;
                var buffer=new StringBuilder(length);
                if(!QueryFullProcessImageName(h,0,buffer,ref length))return null;
                string path=buffer.ToString();
                try
                {
                    if(!string.Equals(Path.GetFileNameWithoutExtension(path),item.Name,StringComparison.OrdinalIgnoreCase))return null;
                    item.PackageName=PackageIdentity.NameFor(h,path);
                    return path;
                }
                catch(ArgumentException) { return null; }
            }
        }

        static string Validate(Instance item, SafeProcessHandle h)
        {
            if (h.IsInvalid) return "Processo non più attivo o permessi insufficienti.";
            long born, ended, kernel, user;
            if (WaitForSingleObject(h,0) != Timeout || !GetProcessTimes(h,out born,out ended,out kernel,out user) || item.Born != born)
                return "Il processo si è chiuso o è cambiato. Ripeti la scansione.";
            bool critical;
            if (!IsProcessCritical(h,out critical) || critical) return "Processo critico o stato non verificabile.";
            int length = 32768;
            var buffer = new StringBuilder(length);
            if (!QueryFullProcessImageName(h,0,buffer,ref length)) return "Eseguibile non verificabile.";
            string path = buffer.ToString();
            if (!string.Equals(Path.GetFileNameWithoutExtension(path),item.Name,StringComparison.OrdinalIgnoreCase))
                return "Il nome del processo è cambiato. Ripeti la scansione.";
            if (!string.IsNullOrEmpty(item.ImagePath) && !string.Equals(path,item.ImagePath,StringComparison.OrdinalIgnoreCase))
                return "Il percorso del processo è cambiato. Ripeti la scansione.";
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (string.IsNullOrEmpty(windows) || path.StartsWith(windows + @"\",StringComparison.OrdinalIgnoreCase))
                return "Componente di Windows protetto.";
            SafeAccessTokenHandle owner;
            if (!OpenProcessToken(h,TokenQuery,out owner)) return "Utente non verificabile.";
            using (owner)
            using (var target = new WindowsIdentity(owner.DangerousGetHandle()))
            using (var caller = WindowsIdentity.GetCurrent())
            {
                if (caller.User == null || !caller.User.Equals(target.User)) return "Processo di un altro utente.";
            }
            using (var me = Process.GetCurrentProcess())
            using (var p = Process.GetProcessById(item.Id))
            {
                if (p.SessionId == 0 || p.SessionId != me.SessionId) return "Servizio o processo di un’altra sessione.";
                if (p.StartTime.ToUniversalTime().ToFileTimeUtc() != item.Born) return "Identità cambiata. Ripeti la scansione.";
            }
            return null;
        }

        internal static string Inspect(Instance item, out bool hasWindow)
        {
            hasWindow = false;
            string reason = Block(item);
            if (reason != null) return reason;
            try
            {
                using (var h = OpenProcess(Query | Synchronize,false,item.Id))
                {
                    reason = Validate(item,h);
                    if (reason != null) return reason;
                    using (var p = Process.GetProcessById(item.Id)) hasWindow = p.MainWindowHandle != IntPtr.Zero;
                    return null;
                }
            }
            catch (Exception) { return "Processo terminato o identità non verificabile."; }
        }

        static string Apply(Instance item, bool force)
        {
            using (var h = OpenProcess(Query | Synchronize | (force ? Terminate : 0),false,item.Id))
            {
                string reason = Validate(item,h);
                if (reason != null) return reason;
                if (force)
                {
                    if (!TerminateProcess(h,1)) return "Windows ha rifiutato la terminazione.";
                }
                else
                {
                    using (var p = Process.GetProcessById(item.Id))
                    {
                        if (p.StartTime.ToUniversalTime().ToFileTimeUtc() != item.Born || WaitForSingleObject(h,0) != Timeout)
                            return "Il processo è cambiato. Ripeti la scansione.";
                        if (!p.CloseMainWindow()) return "Finestra non disponibile. Nessuna chiusura forzata.";
                    }
                }
                uint wait = WaitForSingleObject(h,1000);
                if (wait == Signaled)
                {
                    item.Ended = true;
                    return force ? "Terminazione verificata." : "Chiusura verificata.";
                }
                if (wait == Timeout)
                    return force ? "Terminazione richiesta. Uscita ancora da verificare." :
                        "Chiusura richiesta. Controlla se l’app attende il salvataggio.";
                return "Richiesta inviata. Esito non verificabile.";
            }
        }

        internal static string Execute(Journal journal, Instance item, bool force, bool authorized, Func<bool> confirm)
        {
            string action = force ? "Termina processo" : "Chiedi chiusura";
            string who = item.Identity;
            bool hasWindow;
            string reason = Inspect(item,out hasWindow);
            if (reason == null && ExtraProtection(item) && !authorized) reason = "Protezione attiva per Blender e agenti.";
            if (reason == null && !force && !hasWindow) reason = "Nessuna finestra a cui chiedere la chiusura.";
            if (reason != null)
            {
                journal.Add("Bloccato",action + " · " + who + ". " + reason,item.Scan);
                return reason;
            }
            if (!confirm())
            {
                journal.Add("Annullamento",action + " · " + who + ". Operazione annullata.",item.Scan);
                return "Operazione annullata.";
            }
            // If the request cannot be logged, do not send it.
            journal.Add("Richiesta",action + " · " + who + (item.Mean<0 ? " · verifica in tempo reale" :
                " · CPU media " + App.Pc(item.Mean)) + ".",item.Scan);
            string result;
            try { result = Apply(item,force); }
            catch (Exception ex) { result = "Operazione non verificata (" + ex.GetType().Name + "). Ripeti la scansione."; }
            try { journal.Add(item.Ended ? "Intervento" : "Esito",action + " · " + who + ". " + result,item.Scan); }
            catch (Exception) { result += " Impossibile registrare l’esito."; }
            return result;
        }
    }
}
