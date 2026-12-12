using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace ScopriEX
{
    internal static class SensorResources
    {
        static readonly Dictionary<string,Assembly> Loaded = new Dictionary<string,Assembly>(StringComparer.OrdinalIgnoreCase);
        static readonly Assembly Product = typeof(SensorResources).Assembly;

        internal static void Register() { AppDomain.CurrentDomain.AssemblyResolve += Resolve; }
        static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            string key = new AssemblyName(args.Name).Name;
            lock (Loaded)
            {
                Assembly a;
                if (Loaded.TryGetValue(key,out a)) return a;
                using (var stream = Product.GetManifestResourceStream("EX.Sensor." + key + ".dll"))
                {
                    if (stream == null) return null;
                    using (var copy = new MemoryStream())
                    {
                        stream.CopyTo(copy);
                        a = Assembly.Load(copy.ToArray());
                        Loaded[key] = a;
                        return a;
                    }
                }
            }
        }
        internal static string Notices()
        {
            using (var s = Product.GetManifestResourceStream("EX.Licenze.txt"))
            using (var r = new StreamReader(s)) return r.ReadToEnd();
        }
    }
}
