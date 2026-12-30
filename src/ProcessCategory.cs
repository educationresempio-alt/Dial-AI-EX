using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace DialEX
{
    // Category describes evidence about a disk image. Group describes its launcher.
    // The classification is never used to authorize a process operation.
    internal static class ProcessCategory
    {
        internal const string Windows="Windows", Microsoft="Microsoft", Signed="App firmata";
        internal const string Review="Da verificare", Unavailable="Non verificabile", Legacy="Dati precedenti";
        internal const string Packaged="App in pacchetto",Service="Servizio";
        internal const string Missing="Non disponibile";
        internal static readonly string[] Choices={Review,Unavailable,Windows,Microsoft,Signed,Packaged,Service,App.Self,Legacy};
        static readonly string windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        static readonly string programs=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        static readonly string programs32=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        static readonly string profile=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        static readonly string temporary=Environment.GetEnvironmentVariable("TEMP");
        static readonly HashSet<string> systemNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "svchost","lsass","services","winlogon","smss","csrss","wininit","dwm",
            "explorer","spoolsv","conhost","taskhostw","sihost","fontdrvhost","RuntimeBroker"
        };
        static readonly HashSet<string> publishers=new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Microsoft Windows","Microsoft Windows Publisher","Microsoft Corporation"
        };
        internal static void NormalizeHistory(Work work)
        {
            if(work.Group=="Dial EX" || work.Group=="Scopri Rallentamento EX")work.Group=App.Self;
            if(work.Category=="Dial EX" || work.Category=="Scopri Rallentamento EX")work.Category=App.Self;
            if(work.Group=="Altri processi") work.Group=App.Other;
            if(Choices.Contains(work.Category))return;
            work.Category=Legacy;
            work.Reason="Questa scansione non contiene la verifica dei file. Avvia una nuova scansione.";
            work.Signature=work.Location=Missing;
            work.Publisher="";
        }
        internal static string Summary(IEnumerable<Work> rows)
        {
            var counts=rows.GroupBy(p=>p.Category).Select(g=>g.Key+" "+g.Count());
            return "Categorie dei processi · "+string.Join(" · ",counts)+". Il controllo delle firme non è una scansione antivirus.";
        }
        internal static bool Within(string path,string folder)
        {
            return !string.IsNullOrEmpty(folder) && !string.IsNullOrEmpty(path) &&
                path.StartsWith(folder.TrimEnd('\\')+@"\",StringComparison.OrdinalIgnoreCase);
        }
        internal static void Classify(IEnumerable<Work> rows,Func<string,SignatureResult> read,CancellationToken cancel)
        {
            // Cache only for the current scan. All disk reads follow the timed CPU sampling.
            var cache=new Dictionary<string,SignatureResult>(StringComparer.Ordinal);
            foreach(var work in rows)
            {
                cancel.ThrowIfCancellationRequested();
                SignatureResult result=null;
                if(!work.IsKernel && !string.IsNullOrEmpty(work.ImagePath) && !cache.TryGetValue(work.ImagePath,out result))
                {
                    result=read(work.ImagePath);
                    cache.Add(work.ImagePath,result);
                }
                ClassifyOne(work,result);
            }
        }
        internal static void ClassifyOne(Work work,SignatureResult result)
        {
            work.Publisher="";
            work.Signature=work.Location=Missing;
            if(work.IsKernel)
            {
                work.Category=Windows;
                work.Location="Kernel di Windows";
                work.Signature="Non applicabile";
                work.Reason="Processo System con identificativo riservato al kernel di Windows.";
                return;
            }
            string path=result==null ? null : result.FinalPath;
            work.VerifiedPath=path;
            work.FileId=result==null ? null : result.FileId;
            bool valid=result!=null && result.Status=="Valid";
            bool unsigned=result!=null && result.Status=="Unsigned";
            bool invalid=result!=null && result.Status=="Invalid";
            work.Signature=valid?"Valida":unsigned?"Non rilevata":invalid?"Non valida":"Non verificabile";
            if(valid && !string.IsNullOrWhiteSpace(result.Publisher))work.Publisher=result.Publisher;
            bool temp=Within(path,temporary) || (!string.IsNullOrEmpty(path) && path.IndexOf(@"\Temp\",StringComparison.OrdinalIgnoreCase)>=0);
            bool fromWindows=Within(path,windows);
            bool microsoft=valid && result.MicrosoftRoot && publishers.Contains(work.Publisher);
            if(!string.IsNullOrEmpty(path))
                work.Location=temp?"Cartella temporanea":fromWindows?"Cartella Windows":
                    Within(path,programs) || Within(path,programs32)?"Programmi":
                    Within(path,profile)?"Profilo utente":"Cartella locale";
            if(work.IsSelf)
            {
                work.Category=App.Self;
                work.Reason="Processo di Dial AI EX coinvolto nella diagnosi o nella lettura delle temperature.";
            }
            else if(string.IsNullOrEmpty(path) && work.IsService)
            {
                work.Category=Service;
                work.Reason="Windows ha registrato un servizio con questo processo. Il file e il suo editore non sono verificabili con i permessi attuali.";
            }
            else if(string.IsNullOrEmpty(path))
            {
                work.Category=Unavailable;
                work.Reason="Impossibile identificare il file locale. Il processo può essere protetto, già chiuso o inaccessibile.";
            }
            else if(invalid)
            {
                work.Category=Review;
                work.Reason="La verifica della firma ha rilevato un problema di integrità. Controlla il file con l’antivirus.";
            }
            else if(systemNames.Contains(work.Name) && !fromWindows)
            {
                work.Category=Review;
                work.Reason="Il nome coincide con quello di un componente di Windows, ma il percorso è esterno alla cartella di sistema.";
            }
            else if(temp)
            {
                work.Category=Review;
                work.Reason="Esecuzione da una cartella temporanea. Anche i programmi di installazione usano questa posizione.";
            }
            else if(unsigned && !string.IsNullOrEmpty(work.PackageName))
            {
                work.Category=Packaged;
                work.Location="Cartella del pacchetto";
                work.Reason="Pacchetto registrato da Windows · "+work.PackageName+". Nessuna firma individuale rilevata. La firma del pacchetto non è stata verificata.";
            }
            else if(unsigned)
            {
                work.Category=Review;
                work.Reason="Nessuna firma digitale rilevata. Verifica la provenienza del programma e controlla il file con l’antivirus.";
            }
            else if(!valid || string.IsNullOrEmpty(work.Publisher))
            {
                work.Category=Unavailable;
                work.Reason="Windows non ha potuto confermare la firma o il firmatario con i dati disponibili sul PC.";
            }
            else if(microsoft && fromWindows)
            {
                work.Category=Windows;
                work.Reason="File nella cartella di Windows con firma Microsoft verificata localmente.";
            }
            else if(systemNames.Contains(work.Name))
            {
                work.Category=Review;
                work.Reason="Nome di un componente di sistema senza una catena di firma Microsoft confermata. Verifica il file.";
            }
            else if(microsoft)
            {
                work.Category=Microsoft;
                work.Reason="Firma Microsoft verificata. Il file si trova fuori dalla cartella di Windows.";
            }
            else
            {
                work.Category=Signed;
                work.Reason="Windows ha confermato la firma e identificato l’editore del file.";
            }
        }
    }
}
