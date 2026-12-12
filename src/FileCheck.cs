using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace DialEX
{
    // One user-selected file, read as data. Never load or execute it.
    internal static class FileCheck
    {
        const int Limit=64*1024*1024;
        [StructLayout(LayoutKind.Sequential)]
        struct FileInfo
        {
            internal uint Attributes,CreatedLow,CreatedHigh,AccessLow,AccessHigh,WriteLow,WriteHigh;
            internal uint Volume,LengthHigh,LengthLow,Links,IndexHigh,IndexLow;
        }
        [DllImport("kernel32.dll")]
        static extern bool GetFileInformationByHandle(SafeFileHandle h,out FileInfo info);
        internal static string Identity(SafeFileHandle h)
        {
            FileInfo f;
            if(!GetFileInformationByHandle(h,out f))return null;
            return string.Join("-",f.Volume,f.IndexHigh,f.IndexLow,f.CreatedHigh,f.CreatedLow,
                f.WriteHigh,f.WriteLow,f.LengthHigh,f.LengthLow);
        }

        [DllImport("amsi.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int AmsiInitialize(string app,out IntPtr context);
        [DllImport("amsi.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int AmsiScanBuffer(IntPtr context,[In] byte[] bytes,uint size,string name,IntPtr session,out uint result);
        [DllImport("amsi.dll",ExactSpelling=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern void AmsiUninitialize(IntPtr context);

        internal const string NoProvider="Nessun esito da AMSI. Controlla il file direttamente con l’antivirus installato.";
        internal const string FileChanged="File cambiato o non identificabile. Ripeti la scansione prima di controllarlo.";
        internal static string Interpret(int hr,uint value)
        {
            if(hr!=0)return NoProvider;
            if(value>=32768)return "Minaccia rilevata dal provider AMSI. Verifica subito il file con l’antivirus del PC.";
            if(value>=16384 && value<=20479)return "Contenuto bloccato dai criteri del PC. Contatta l’amministratore.";
            if(value>1)return "Esito AMSI non conclusivo. Esegui un controllo con l’antivirus del PC.";
            return "Nessuna minaccia segnalata da AMSI su questo file. Il risultato non garantisce che il programma sia sicuro.";
        }
        internal static string Scan(Work work)
        {
            string path=work.VerifiedPath;
            try
            {
                if(string.IsNullOrEmpty(work.FileId) || !SignatureReader.IsLocalFile(path))return FileChanged;
                byte[] bytes;
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    if(Identity(stream.SafeFileHandle)!=work.FileId)return FileChanged;
                    if(stream.Length==0 || stream.Length>Limit)
                        return "Controllo integrato disponibile per file non vuoti fino a 64 MiB. Usa «Mostra file» e l’antivirus.";
                    bytes=new byte[(int)stream.Length];
                    int offset=0;
                    while(offset<bytes.Length)
                    {
                        int n=stream.Read(bytes,offset,bytes.Length-offset);
                        if(n==0)return FileChanged;
                        offset+=n;
                    }
                }
                IntPtr context;
                if(AmsiInitialize(App.Name+" "+App.Version,out context)!=0 || context==IntPtr.Zero)return NoProvider;
                try
                {
                    uint result;
                    int hr=AmsiScanBuffer(context,bytes,(uint)bytes.Length,Path.GetFileName(path),IntPtr.Zero,out result);
                    return Interpret(hr,result);
                }
                finally { AmsiUninitialize(context); }
            }
            catch(IOException) {return FileChanged;}
            catch(UnauthorizedAccessException) {return "Accesso al file negato. Usa l’antivirus del PC.";}
            catch(System.Security.SecurityException) {return NoProvider;}
            catch(TypeLoadException) {return NoProvider;}
            catch(ExternalException) {return NoProvider;}
        }
    }
}
