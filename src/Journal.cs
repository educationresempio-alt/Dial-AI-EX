using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace DialEX
{
    internal sealed class Journal
    {
        public readonly string Root, Reports, Log;
        public static string DefaultPath
        {
            get { return DataPath(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)); }
        }
        internal static string DataPath(string home)
        {
            string current = Path.Combine(home, App.Name);
            // Reuse an existing archive in place. Never overwrite, copy or move user data.
            if (HasData(current)) return current;
            foreach (var name in new[] { "Dial EX", "Scopri Rallentamento EX" })
            {
                string previous = Path.Combine(home, name);
                if (HasData(previous)) return previous;
            }
            return current;
        }
        static bool HasData(string root)
        {
            string reports = Path.Combine(root, "Rapporti");
            return File.Exists(Path.Combine(root, "registro.jsonl")) ||
                (Directory.Exists(reports) && Directory.EnumerateFiles(reports, "*.json").Any());
        }
        public Journal(string path)
        {
            Root = path;
            Reports = Path.Combine(Root, "Rapporti");
            Log = Path.Combine(Root, "registro.jsonl");
            Directory.CreateDirectory(Reports);
        }
        static readonly Encoding Utf8 = new UTF8Encoding(false);
        static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = 4000000 }; }
        public void Add(string kind, string message, string scan)
        {
            var row = new LogEntry { When = App.Now(), Kind = kind, Text = message, Scan = scan ?? "", Origin = App.Name + " " + App.Version };
            var line = Json().Serialize(row) + Environment.NewLine;
            for (int i = 0; ; ++i)
            {
                try { File.AppendAllText(Log, line, Utf8); break; }
                catch (IOException) { if (i >= 7) throw; Thread.Sleep(40); }
            }
        }
        public List<LogEntry> Recent(int limit)
        {
            var entries = new Queue<LogEntry>();
            if (!File.Exists(Log)) return new List<LogEntry>();
            var js = Json();
            foreach (string line in File.ReadLines(Log, Utf8))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                LogEntry item;
                try { item = js.Deserialize<LogEntry>(line); }
                catch (Exception) { item = null; }
                if (item == null) item = new LogEntry { Kind = "Avviso", Text = "Voce illeggibile. Controlla il registro originale." };
                entries.Enqueue(item);
                if (entries.Count > limit) entries.Dequeue();
            }
            return entries.Reverse().ToList();
        }
        public List<Report> History(int limit)
        {
            var list = new List<Report>();
            foreach (var file in Directory.EnumerateFiles(Reports, "*.json").OrderByDescending(f => f, StringComparer.Ordinal).Take(limit))
            {
                try
                {
                    var r = Json().Deserialize<Report>(File.ReadAllText(file, Utf8));
                    Guid check;
                    if (r != null && r.Points != null && r.Points.Count > 0 && Guid.TryParseExact(r.Id, "N", out check))
                    {
                        if(r.Processes==null) r.Processes=new List<Work>();
                        foreach(var w in r.Processes)ProcessCategory.NormalizeHistory(w);
                        list.Add(r);
                    }
                }
                catch (ArgumentException) { }
                catch (InvalidOperationException) { }
                catch (IOException) { }
            }
            return list;
        }
        public string HtmlPath(Report r) { return Path.Combine(Reports, Stem(r) + ".html"); }
        static string Stem(Report r)
        {
            Guid id;
            if (!Guid.TryParseExact(r.Id, "N", out id)) throw new InvalidDataException("Identificativo del rapporto non valido.");
            return DateTimeOffset.Parse(r.Started).UtcDateTime.ToString("yyyyMMdd-HHmmss") + "-" + id.ToString("N");
        }
        public void Save(Report r, Report previous)
        {
            string target = Path.Combine(Reports, Stem(r) + ".json");
            File.WriteAllText(target + ".tmp", Json().Serialize(r), Utf8);
            File.WriteAllText(HtmlPath(r), Html.Render(r, previous), Utf8);
            File.Move(target + ".tmp", target);
        }
        public Report Scan(int seconds, CancellationToken token, Action<int, string> progress)
        {
            if (seconds < 3 || seconds > 120) throw new ArgumentOutOfRangeException("seconds", "Scegli una durata da 3 a 120 secondi.");
            var r = new Report();
            Add("Avvio", "Scansione locale richiesta per " + seconds + " secondi.", r.Id);
            try
            {
                var previous = History(1).FirstOrDefault();
                new WindowsProbe(r).Run(seconds, token, progress, msg =>
                {
                    r.Steps.Add(msg);
                    Add("Verifica", msg, r.Id);
                });
                token.ThrowIfCancellationRequested();
                foreach (var msg in r.Warnings) Add("Avviso", msg, r.Id);
                Save(r, previous);
                Add("Diagnosi", r.Finding + ". " + r.Summary(), r.Id);
                foreach (var msg in r.Actions) Add("Proposta", msg, r.Id);
                if (previous != null) Add("Confronto", r.Compare(previous), r.Id);
                Add("Conclusione", "Rapporti HTML e JSON salvati. Nessuna modifica alle impostazioni del PC.", r.Id);
                return r;
            }
            catch (OperationCanceledException) { Add("Annullamento", "Scansione interrotta. Nessuna diagnosi conclusiva.", r.Id); throw; }
            catch (Exception ex) { Add("Errore", "Scansione incompleta (" + ex.GetType().Name + "). " + ex.Message, r.Id); throw; }
        }
    }
}
