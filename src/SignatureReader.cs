using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace DialEX
{
    internal sealed class SignatureResult
    {
        internal string Status = "Unknown", Publisher = "";
        internal bool MicrosoftRoot;
        internal string FinalPath = "", FileId;
    }

    // Inspect the on-disk executable. This does not inspect memory or determine whether the code is benign.
    internal static class SignatureReader
    {
        const uint FileChoice=1, CatalogChoice=2, NoUI=2, VerifyAction=1, CloseAction=2;
        const uint CacheOnly=0x1000, DisableMd2Md4=0x2000, NoRevocation=0x10;
        const uint NoSignature=0x800B0100, BadDigest=0x80096010;
        static readonly Guid GenericVerifyV2=new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");

        [StructLayout(LayoutKind.Sequential)]
        struct TrustData
        {
            internal int Size;
            internal IntPtr Policy, Client;
            internal uint UI, Revocation, Choice;
            internal IntPtr Subject;
            internal uint Action;
            internal IntPtr State, URL;
            internal uint Flags, Context;
            internal IntPtr Settings;
        }

        [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
        struct FileSubject
        {
            internal int Size;
            internal string Path;
            internal IntPtr Handle, SubjectGuid;
        }

        [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
        struct CatalogSubject
        {
            internal int Size, Version;
            internal string Catalog, Tag, Path;
            internal IntPtr Handle, Hash;
            internal int HashSize;
            internal IntPtr Context, Admin;
        }

        [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
        struct CatalogInfo
        {
            internal int Size;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] internal string Path;
        }

        // CRYPT_PROVIDER_SGNR. FILETIME has two DWORDs and 4-byte alignment.
        [StructLayout(LayoutKind.Sequential)]
        struct Signer
        {
            internal int Size, TimeLow, TimeHigh, Count;
            internal IntPtr Certificates;
            internal int Type;
            internal IntPtr Message;
            internal int Error, Countersigners;
            internal IntPtr CountersignerData, Chain;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct CertificatePrefix
        {
            internal int Size;
            internal IntPtr Certificate;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PolicyParameters
        {
            internal int Size, Flags;
            internal IntPtr Extra;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PolicyStatus
        {
            internal int Size, Error, Chain, Element;
            internal IntPtr Extra;
        }

        [DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
        static extern uint GetFinalPathNameByHandleW(SafeFileHandle file,StringBuilder buffer,int length,int flags);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true)]
        static extern uint WinVerifyTrust(IntPtr window,ref Guid action,ref TrustData data);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true)]
        static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true)]
        static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr data,int index,bool counter,int subIndex);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true)]
        static extern IntPtr WTHelperGetProvCertFromChain(IntPtr signer,int index);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("crypt32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int CertGetNameStringW(IntPtr cert,int type,int flags,[MarshalAs(UnmanagedType.LPStr)] string oid,
            StringBuilder buffer,int length);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("crypt32.dll",ExactSpelling=true)]
        static extern bool CertVerifyCertificateChainPolicy(IntPtr policy,IntPtr chain,ref PolicyParameters parameters,ref PolicyStatus result);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
        static extern bool CryptCATAdminAcquireContext2(out IntPtr admin,IntPtr subsystem,string algorithm,IntPtr policy,int flags);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true)]
        static extern bool CryptCATAdminReleaseContext(IntPtr admin,int flags);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true)]
        static extern bool CryptCATAdminCalcHashFromFileHandle2(IntPtr admin,SafeFileHandle file,ref int length,[Out] byte[] hash,int flags);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true,SetLastError=true)]
        static extern IntPtr CryptCATAdminEnumCatalogFromHash(IntPtr admin,byte[] hash,int length,int flags,IntPtr prior);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true)]
        static extern bool CryptCATCatalogInfoFromContext(IntPtr catalog,ref CatalogInfo info,int flags);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wintrust.dll",ExactSpelling=true)]
        static extern bool CryptCATAdminReleaseCatalogContext(IntPtr admin,IntPtr catalog,int flags);

        static SignatureResult VerifiedSigner(IntPtr state)
        {
            var result=new SignatureResult();
            if(state==IntPtr.Zero)return result;
            IntPtr data=WTHelperProvDataFromStateData(state);
            if(data==IntPtr.Zero)return result;
            IntPtr source=WTHelperGetProvSignerFromChain(data,0,false,0);
            if(source==IntPtr.Zero || Marshal.ReadInt32(source)<Marshal.SizeOf(typeof(Signer)))return result;
            var signer=(Signer)Marshal.PtrToStructure(source,typeof(Signer));
            if(signer.Error!=0 || signer.Count<1 || signer.Chain==IntPtr.Zero)return result;
            IntPtr leaf=WTHelperGetProvCertFromChain(source,0);
            if(leaf==IntPtr.Zero || Marshal.ReadInt32(leaf)<Marshal.SizeOf(typeof(CertificatePrefix)))return result;
            IntPtr cert=((CertificatePrefix)Marshal.PtrToStructure(leaf,typeof(CertificatePrefix))).Certificate;
            if(cert==IntPtr.Zero)return result;

            // Read only the leaf common name from the chain that actually passed verification.
            var name=new StringBuilder(512);
            int length=CertGetNameStringW(cert,3,0,"2.5.4.3",name,name.Capacity);
            if(length<=1 || length>=name.Capacity || length!=name.Length+1)return result;
            var parameters=new PolicyParameters {Size=Marshal.SizeOf(typeof(PolicyParameters))};
            var status=new PolicyStatus {Size=Marshal.SizeOf(typeof(PolicyStatus))};
            // CERT_CHAIN_POLICY_MICROSOFT_ROOT. Never enable the test root flag.
            result.MicrosoftRoot=CertVerifyCertificateChainPolicy(new IntPtr(7),signer.Chain,ref parameters,ref status) && status.Error==0;
            result.Status="Valid";
            result.Publisher=name.ToString();
            return result;
        }

        static SignatureResult Verify(uint choice,object subject)
        {
            // No online revocation or URL retrieval. An offline trust decision is not a revocation list update.
            var guid=GenericVerifyV2;
            var data=new TrustData {
                Size=Marshal.SizeOf(typeof(TrustData)), UI=NoUI, Choice=choice, Action=VerifyAction,
                Flags=CacheOnly|DisableMd2Md4|NoRevocation, Subject=Marshal.AllocHGlobal(Marshal.SizeOf(subject))
            };
            try
            {
                Marshal.StructureToPtr(subject,data.Subject,false);
                try
                {
                    uint code=WinVerifyTrust(new IntPtr(-1),ref guid,ref data);
                    if(code==0)return VerifiedSigner(data.State);
                    if(code==BadDigest)return new SignatureResult {Status="Invalid"};
                    if(code==NoSignature && choice==FileChoice)return new SignatureResult {Status="Unsigned"};
                    return new SignatureResult();
                }
                finally
                {
                    data.Action=CloseAction;
                    try { WinVerifyTrust(new IntPtr(-1),ref guid,ref data); }
                    finally { Marshal.DestroyStructure(data.Subject,subject.GetType()); }
                }
            }
            finally { Marshal.FreeHGlobal(data.Subject); }
        }

        // Null denotes no local catalog entry for this hash. A failed lookup is distinct from absence.
        static SignatureResult Catalog(string path,SafeFileHandle file,string algorithm)
        {
            IntPtr admin;
            if(!CryptCATAdminAcquireContext2(out admin,IntPtr.Zero,algorithm,IntPtr.Zero,0))return new SignatureResult();
            try
            {
                byte[] hash=new byte[algorithm=="SHA256"?32:20];
                int size=hash.Length;
                if(!CryptCATAdminCalcHashFromFileHandle2(admin,file,ref size,hash,0) || size!=hash.Length)return new SignatureResult();
                IntPtr catalog=CryptCATAdminEnumCatalogFromHash(admin,hash,size,0,IntPtr.Zero);
                if(catalog==IntPtr.Zero)
                {
                    int error=Marshal.GetLastWin32Error();
                    return error==1168 || error==unchecked((int)0x80092004) ? null : new SignatureResult();
                }
                try
                {
                    var info=new CatalogInfo { Size=Marshal.SizeOf(typeof(CatalogInfo)) };
                    if(!CryptCATCatalogInfoFromContext(catalog,ref info,0) || !IsLocalFile(info.Path))return new SignatureResult();
                    var pin=GCHandle.Alloc(hash,GCHandleType.Pinned);
                    try
                    {
                        var subject=new CatalogSubject {
                            Size=Marshal.SizeOf(typeof(CatalogSubject)), Catalog=info.Path, Path=path, Handle=file.DangerousGetHandle(),
                            Tag=BitConverter.ToString(hash).Replace("-",""), Hash=pin.AddrOfPinnedObject(), HashSize=size, Admin=admin
                        };
                        return Verify(CatalogChoice,subject);
                    }
                    finally { pin.Free(); }
                }
                finally { CryptCATAdminReleaseCatalogContext(admin,catalog,0); }
            }
            finally { CryptCATAdminReleaseContext(admin,0); }
        }

        internal static bool IsLocalFile(string path)
        {
            if(string.IsNullOrEmpty(path) || path.Length<4 || path[1]!=':' || path[2]!='\\' ||
                path.IndexOf(':',2)>=0 || !string.Equals(path,Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase))return false;
            DriveType drive=new DriveInfo(path.Substring(0,3)).DriveType;
            if(drive!=DriveType.Fixed && drive!=DriveType.Removable && drive!=DriveType.CDRom && drive!=DriveType.Ram)return false;
            // Do not follow links or directory junctions to network locations.
            for(int i=path.IndexOf('\\',3);i>=0;i=path.IndexOf('\\',i+1))
                if((File.GetAttributes(path.Substring(0,i))&FileAttributes.ReparsePoint)!=0)return false;
            return (File.GetAttributes(path)&(FileAttributes.ReparsePoint|FileAttributes.Directory))==0;
        }

        internal static SignatureResult Read(string path)
        {
            try
            {
                if(!IsLocalFile(path))return new SignatureResult();
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    var file=stream.SafeFileHandle;
                    var buffer=new StringBuilder(512);
                    uint length=GetFinalPathNameByHandleW(file,buffer,buffer.Capacity,0);
                    if(length<7 || length>=buffer.Capacity || !buffer.ToString().StartsWith(@"\\?\",StringComparison.Ordinal))
                        return new SignatureResult();
                    string resolved=buffer.ToString().Substring(4);
                    if(!string.Equals(path,resolved,StringComparison.OrdinalIgnoreCase) && !IsLocalFile(resolved))return new SignatureResult();
                    path=resolved;
                    var subject=new FileSubject {Size=Marshal.SizeOf(typeof(FileSubject)),Path=path,Handle=file.DangerousGetHandle()};
                    var result=Verify(FileChoice,subject);
                    if(result.Status!="Valid" && result.Status!="Invalid")
                    {
                        foreach(string algorithm in new[]{"SHA256","SHA1"})
                        {
                            var catalog=Catalog(path,file,algorithm);
                            if(catalog==null)continue;
                            if(catalog.Status=="Valid") { result=catalog; break; }
                            // Catalog errors do not prove that the local member was modified.
                            result=new SignatureResult();
                        }
                    }
                    result.FinalPath=path;
                    result.FileId=FileCheck.Identity(file);
                    return result;
                }
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            catch(ArgumentException) { }
            catch(NotSupportedException) { }
            catch(System.Security.SecurityException) { }
            catch(ExternalException) { }
            catch(TypeLoadException) { }
            return new SignatureResult();
        }
    }
}
