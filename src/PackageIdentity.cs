using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace DialEX
{
    // A package registration identifies an app. It does not confirm the signature of its executable.
    internal static class PackageIdentity
    {
        const int NeedBuffer=122;

        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int GetPackageFullName(SafeProcessHandle process,ref int length,StringBuilder name);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int GetPackagePathByFullName(string name,ref int length,StringBuilder directory);
        [DllImport("kernel32.dll",ExactSpelling=true)]
        static extern int GetPackageId(SafeProcessHandle process,ref int bytes,IntPtr buffer);

        [StructLayout(LayoutKind.Sequential)]
        struct PackageId
        {
            internal uint Reserved,Architecture;
            internal ulong Version;
            internal IntPtr Name,Publisher,ResourceId,PublisherId;
        }

        static bool ContainsImage(string directory,string imagePath)
        {
            if(string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(imagePath))return false;
            string root=directory.TrimEnd('\\');
            if(root.Length<4 || root[1]!=':' || root[2]!='\\' || root.IndexOf(':',2)>=0 ||
                !string.Equals(Path.GetFullPath(root),root,StringComparison.OrdinalIgnoreCase))return false;
            return imagePath.Length>root.Length+1 && imagePath.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase) &&
                imagePath.IndexOf(':',2)<0 && string.Equals(Path.GetFullPath(imagePath),imagePath,StringComparison.OrdinalIgnoreCase);
        }

        // The caller owns the handle and obtains imagePath from the very same process.
        internal static string NameFor(SafeProcessHandle handle,string imagePath)
        {
            if(handle==null || handle.IsClosed || handle.IsInvalid || string.IsNullOrEmpty(imagePath))return null;
            try
            {
                int count=0;
                if(GetPackageFullName(handle,ref count,null)!=NeedBuffer || count<2 || count>512)return null;
                var fullName=new StringBuilder(count);
                if(GetPackageFullName(handle,ref count,fullName)!=0)return null;

                string identity=fullName.ToString();
                count=0;
                if(GetPackagePathByFullName(identity,ref count,null)!=NeedBuffer || count<2 || count>32768)return null;
                var folder=new StringBuilder(count);
                if(GetPackagePathByFullName(identity,ref count,folder)!=0 || !ContainsImage(folder.ToString(),imagePath))return null;

                // Use PACKAGE_ID.name directly. Do not retain the full name, publisher ID or directory.
                int bytes=0;
                if(GetPackageId(handle,ref bytes,IntPtr.Zero)!=NeedBuffer || bytes<Marshal.SizeOf(typeof(PackageId)) || bytes>65536)return null;
                IntPtr buffer=Marshal.AllocHGlobal(bytes);
                try
                {
                    if(GetPackageId(handle,ref bytes,buffer)!=0)return null;
                    var id=(PackageId)Marshal.PtrToStructure(buffer,typeof(PackageId));
                    string name=Marshal.PtrToStringUni(id.Name);
                    if(string.IsNullOrWhiteSpace(name) || !identity.StartsWith(name+"_",StringComparison.Ordinal))return null;
                    return name;
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            catch(ArgumentException) { }
            catch(NotSupportedException) { }
            catch(ObjectDisposedException) { }
            catch(System.Security.SecurityException) { }
            catch(EntryPointNotFoundException) { }
            return null;
        }
    }
}
