using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using Microsoft.Win32;

namespace DialEX
{
    internal enum DriverState { Missing, Running, Stopped, Unknown }

    internal static class SensorSetup
    {
        internal const string Version="2.2.0";
        const string Digest="1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032";

        internal static bool Admin()
        {
            using(var user=WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
        }

        internal static DriverState State()
        {
            try
            {
                using(var service=new ServiceController("PawnIO"))
                {
                    if(service.Status==ServiceControllerStatus.Running) return DriverState.Running;
                    return DriverState.Stopped;
                }
            }
            catch(InvalidOperationException e)
            {
                var cause=e.InnerException as Win32Exception;
                if(cause==null || cause.NativeErrorCode!=1060) return DriverState.Unknown;
                try
                {
                    // A pending restart or a different service registration must not trigger a downgrade.
                    using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO"))
                    using(var key32=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO"))
                    using(var driver=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO"))
                        return key==null && key32==null && driver==null ? DriverState.Missing : DriverState.Stopped;
                }
                catch(Exception) { return DriverState.Unknown; }
            }
            catch(Exception) { return DriverState.Unknown; }
        }

        internal static string Describe(DriverState state)
        {
            switch(state)
            {
                case DriverState.Running: return "PawnIO attivo";
                case DriverState.Missing: return "PawnIO assente";
                case DriverState.Stopped: return "PawnIO inattivo";
                default: return "Stato di PawnIO non disponibile";
            }
        }

        internal static string Hint(DriverState state,bool privileged)
        {
            if(state==DriverState.Missing)
                return "Per i sensori mancanti apri Temperature → Configura sensori e valuta l’installazione di PawnIO.";
            if(state==DriverState.Stopped)
                return "PawnIO risulta installato ma inattivo. Controlla il driver dopo il riavvio di Windows.";
            if(!privileged)
                return "Apri Temperature → Configura sensori e attiva la lettura automatica oppure autorizza il lettore per questa sessione.";
            return "Sensori incompleti anche con privilegi elevati. Controlla i nomi delle sonde e le fonti pubblicate dal produttore.";
        }

        internal static bool Matches(Stream input,string digest=Digest)
        {
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","")==digest;
        }

        // Use the original package, never a path or a command from a report or the registry.
        internal static int WithVerifiedSetup(Func<string,int> run,bool service=false)
        {
            string folder=Path.Combine(Path.GetTempPath(),"DialEX-"+Guid.NewGuid().ToString("N"));
            string path=Path.Combine(folder,service?"Dial-AI-EX-Sensori.msi":"PawnIO_setup.exe");
            if(folder.Length<3 || folder[1]!=':' || new DriveInfo(folder.Substring(0,3)).DriveType!=DriveType.Fixed)
                throw new IOException("Per l’installazione serve una cartella temporanea su disco locale.");
            Directory.CreateDirectory(folder);
            bool created=false;
            try
            {
                using(var packed=typeof(SensorSetup).Assembly.GetManifestResourceStream(service?"EX.Sensors.msi":"EX.PawnIO_setup.exe"))
                using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    created=true;
                    if(packed==null) throw new InvalidDataException("Pacchetto di installazione assente.");
                    packed.CopyTo(output);
                }
                using(var locked=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    if(!Matches(locked,service?SensorDigest.Value:Digest) || !SignatureReader.IsLocalFile(path))
                        throw new InvalidDataException("Controllo del pacchetto non riuscito. Operazione interrotta.");
                    if(service) return run(path);
                    var result=SignatureReader.Read(path);
                    if(result.Status!="Valid" || result.Publisher!="namazso.eu" ||
                        !string.Equals(result.FinalPath,path,StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Windows non ha confermato la firma di namazso.eu. Installer bloccato.");
                    return run(path);
                }
            }
            finally
            {
                try { if(created) File.Delete(path); Directory.Delete(folder,false); }
                catch(IOException) { }
                catch(UnauthorizedAccessException) { }
            }
        }

        internal static int InstallService()
        {
            return WithVerifiedSetup(path=>{
                if(AutomaticSensors.RunningPid()>0) return 0;
                var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),
                    "/i \""+path+"\" /passive /norestart") {
                    WorkingDirectory=Environment.SystemDirectory, UseShellExecute=true, Verb="runas" };
                using(var installer=Process.Start(info))
                {
                    if(installer==null) throw new InvalidOperationException("Installer non avviato.");
                    installer.WaitForExit();
                    return installer.ExitCode;
                }
            },true);
        }

        internal static int Install()
        {
            return WithVerifiedSetup(path=>{
                if(State()!=DriverState.Missing)
                    throw new InvalidOperationException("Stato di PawnIO cambiato. Ricontrolla i sensori.");
                var info=new ProcessStartInfo(path,"-install") {
                    WorkingDirectory=Environment.SystemDirectory, UseShellExecute=true, Verb="runas" };
                using(var installer=Process.Start(info))
                {
                    if(installer==null) throw new InvalidOperationException("Installer non avviato.");
                    installer.WaitForExit();
                    return installer.ExitCode;
                }
            });
        }
    }
}
