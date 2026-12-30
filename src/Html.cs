using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;

namespace DialEX
{
    internal static class Html
    {
        static string E(string value) { return WebUtility.HtmlEncode(value ?? ""); }
        static string Css(double n) { return n.ToString("0.##", CultureInfo.InvariantCulture); }
        static string Bar(double n)
        {
            return "<div class='bar'><i style='width:" + Css(App.Bound(n)) + "%'></i></div>";
        }
        static string Card(string label, string value, string caption)
        {
            return "<section><small>" + E(label) + "</small><strong>" + E(value) + "</strong><div>" + E(caption) + "</div></section>";
        }

        public static string Render(Report r, Report previous)
        {
            var s = new StringBuilder(@"<!doctype html><html lang='it'><meta charset='utf-8'>
<meta name='viewport' content='width=device-width,initial-scale=1'>
<meta http-equiv='Content-Security-Policy' content=""default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'"">
<title>Dial AI EX · Rapporto locale</title><style>
:root{color-scheme:dark;--base:#101215;--panel:#1b1f24;--line:#343b42;--raised:#252a31;--ink:#f5f6f7;--muted:#aab3c0;--accent:#bef568;--blue:#70d6eb;--purple:#baa4ff;--amber:#ffbc72}
*{box-sizing:border-box}body{margin:0 auto;max-width:1120px;padding:35px 28px;background:var(--base);color:var(--ink);font:15px/1.5 'Segoe UI',sans-serif;font-variant-numeric:tabular-nums}
header,footer,.row{display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap}
header{margin-bottom:26px;font-weight:650}b{color:var(--accent)}header em{font-size:30px;font-weight:750;letter-spacing:-1px}
header b{vertical-align:6px;color:var(--base);background:var(--accent);border-radius:6px;padding:2px 6px;margin-left:4px}
small,.tag{font-weight:650;letter-spacing:1.15px;text-transform:uppercase;font-size:11px;color:var(--muted)}
h1{font-size:30px;line-height:1.25;margin:6px 0 16px}h2{font-size:19px;margin:0 0 13px}p{margin:8px 0}
section,article{border:1px solid var(--line);background:var(--panel);padding:22px;border-radius:16px;margin-bottom:16px;break-inside:avoid}
.hero{border-left:4px solid var(--accent);padding:24px}.hero small{color:var(--accent)}.hero p{max-width:90ch}
.cards{display:grid;grid-template-columns:repeat(4,1fr);gap:12px}.cards section{padding:18px}
.cards section:nth-child(1) small{color:var(--accent)}.cards section:nth-child(2) small{color:var(--blue)}
.cards section:nth-child(3) small{color:var(--purple)}.cards section:nth-child(4) small{color:var(--amber)}
strong{font-size:28px;display:block;margin:4px 0}section div,footer,.sub{color:var(--muted);font-size:13px}
.row h2{color:var(--ink)}.plot{height:122px;display:flex;align-items:flex-end;gap:3px;background:linear-gradient(to bottom,var(--line) 1px,transparent 1px);background-size:100% 25%;border-bottom:1px solid var(--line);margin:12px 0 6px}
.plot i{flex:1;background:var(--accent);border-radius:3px 3px 0 0}.plot i.hot{background:var(--amber)}
article{break-inside:auto;overflow:auto}table{width:100%;border-collapse:collapse}
td,th{text-align:right;font-size:14px;border-bottom:1px solid var(--line);padding:11px 9px;vertical-align:middle}
th{font-size:12px;color:var(--muted);background:var(--raised)}td:first-child,th:first-child,td:nth-child(2),th:nth-child(2){text-align:left}
tr{break-inside:avoid}tbody tr:hover{background:var(--raised)}.bar{width:90px;background:var(--line);border-radius:4px}.bar i{display:block;height:6px;background:var(--accent);border-radius:4px}
.categories{display:flex;flex-wrap:wrap;gap:8px;margin:12px 0}.category{display:inline-block;background:var(--raised);border-radius:7px;padding:3px 8px;font-size:13px;font-weight:600;color:var(--muted)}
.review .category,.category.review{color:var(--amber)}.system .category,.category.system{color:var(--blue)}.signed .category,.category.signed{color:var(--purple)}
.leaders{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:18px}.leaders h3{margin:0 0 4px;color:var(--blue);font-size:15px}
.leaders dl{display:grid;grid-template-columns:auto minmax(0,1fr);margin:0}.leaders dt,.leaders dd{padding:7px 0;border-bottom:1px solid var(--line)}
.leaders dd{display:flex;justify-content:space-between;align-items:baseline;gap:8px;margin:0;padding-left:14px;color:var(--ink);overflow-wrap:anywhere}
.leaders dd b{white-space:nowrap}.processes table{table-layout:fixed}.processes :is(th,td){overflow-wrap:anywhere}
.processes :is(th,td):nth-child(-n+3){text-align:left}.processes th:nth-child(2){width:23%}.processes th:nth-child(4),.processes th:nth-child(5){width:12%}.processes th:nth-child(6){width:19%}
.processes .sub{display:block;margin-top:3px}.processes .bar{margin:5px 0 0 auto;max-width:100%}
.processes input{accent-color:var(--accent);margin:0 6px 0 0}.processes label{display:inline-block;cursor:pointer;padding:9px 16px 9px 0;font-weight:600}
@media screen{#review-only:checked~table tbody tr:not(.review),#without-agents:checked~table tbody tr:not(.outside){display:none}}
@media screen and (max-width:900px){
.leaders{grid-template-columns:1fr}.processes :is(table,tbody){display:block}.processes thead{position:absolute;clip-path:inset(100%);height:1px;width:1px;overflow:hidden}
.processes tr{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));border-top:1px solid var(--line);padding:10px 0}
.processes td{border:0;text-align:left;padding:5px}.processes td:first-child,.processes td:last-child{grid-column:1/-1}
.processes [data-label]::before{content:attr(data-label);display:block;font-size:12px;color:var(--muted);font-weight:600}
.processes .bar{display:none}.processes td:last-child .sub{display:inline-block;margin-left:12px}}
@media screen and (max-width:480px){.leaders dl{display:block}.leaders dt{border:0;padding:7px 0 0}.leaders dd{padding:1px 0 7px}}
@media print{.processes input,.processes label{display:none}.processes :is(.sub,.category),.leaders dl{font-size:10px}.leaders{gap:12px}.leaders dd{padding-left:6px}}
li{margin:7px 0}ul{padding-left:20px;margin-bottom:0}.warn{border-left:4px solid var(--amber)}
@media(max-width:720px){body{padding:14px}.cards{grid-template-columns:repeat(2,minmax(0,1fr))}.bar{display:none}strong{font-size:22px}h1{font-size:24px}section,article,.cards section{padding:14px}}
@media print{:root{color-scheme:light;--base:#fff;--panel:#fff;--line:#ccd2d8;--raised:#f0f3f5;--ink:#101215;--muted:#435064;--accent:#306522;--blue:#086184;--purple:#653690;--amber:#974907}
body{padding:0;print-color-adjust:exact}article{overflow:visible}.cards{grid-template-columns:repeat(4,1fr)}td,th{font-size:11px;padding:6px}.bar{width:40px}}
</style><body><header><span><em>Dial AI</em> <b>EX</b></span><span class='sub'>");
            s.Append(E(App.Local(r.Started)) + " · " + r.Seconds.ToString("0.#") + " s di misura</span></header>");
            s.Append("<section class='hero'><small>Diagnosi locale</small><h1>" + E(r.Finding) + "</h1>");
            foreach (var a in r.Actions) s.Append("<p>" + E(a) + "</p>");
            s.Append("</section><div class='cards'>");
            s.Append(Card("CPU media", App.Pc(r.Cpu), "Picco " + App.Pc(r.Peak)));
            s.Append(Card("CPU senza agenti", App.Pc(r.Other), "Esclusi ChatGPT, Codex, i loro discendenti e Dial AI EX"));
            s.Append(Card("RAM disponibile", App.Gb(r.Free), "Minimo su " + App.Gb(r.Memory)));
            s.Append(Card("Disco più attivo", App.Pc(r.Disk), r.Drives.Count == 0 ? "Nessun dato" : "Media · disco " + r.Drives.First().Name));
            s.Append("</div>");
            ProcessLeaders(s,r);
            s.Append("<section><div class='row'><h2>Carico della CPU</h2><span>" + r.Points.Count + " intervalli · arancio da 85%</span></div><div class='plot'>");
            double prev = 0;
            foreach (var p in r.Points)
            {
                s.Append("<i title='" + p.Seconds + " s · " + App.Pc(p.Cpu) + "' class='" + (p.Cpu >= 85 ? "hot" : "") +
                    "' style='height:" + Css(p.Cpu) + "%;flex-grow:" + Css(p.Seconds - prev) + "'></i>");
                prev = p.Seconds;
            }
            s.Append("</div><div class='row'><span>0 s</span><span>" + r.Seconds.ToString("0.#") + " s</span></div>");
            s.Append("<p>App ChatGPT e Codex <b>" + App.Pc(r.Direct) + "</b> · Processi discendenti <b>" + App.Pc(r.Child) +
                "</b> · CPU senza agenti <b>" + App.Pc(r.Other) + "</b> · Dial AI EX <b>" + App.Pc(r.Diagnostic) + "</b> · Non attribuita <b>" + App.Pc(r.Unknown) + "</b></p>");
            s.Append("<p class='sub'>Il gruppo dipende dai processi ancora visibili. Le percentuali sono riferite alla capacità totale. Arrotondamenti e letture non simultanee possono produrre piccoli scarti.</p></section>");
            if (r.Temperatures!=null) TemperatureTable(s,r.Temperatures);
            if (previous != null)
            {
                s.Append("<section><h2>Confronto con la scansione precedente</h2><p>" + E(r.Compare(previous)) + "</p>");
                s.Append("<p class='sub'>Confronta prove con lo stesso carico e durata simile. La differenza da sola non dimostra l’efficacia di un intervento.</p></section>");
            }
            ProcessTable(s,r);
            if (r.Drives.Count > 0)
            {
                s.Append("<section><h2>Dischi fisici</h2><table><tr><th>Disco</th><th>Attività media</th><th>Picco</th><th>Operazioni</th><th>Latenza media</th></tr>");
                foreach (var d in r.Drives) s.Append("<tr><td>" + E(d.Name) + "</td><td>" + App.Pc(d.Busy) + "</td><td>" +
                    App.Pc(d.MaxBusy) + "</td><td>" + d.Operations + "</td><td>" + (d.LatencyMs < 0 ? "n.d." : d.LatencyMs + " ms") + "</td></tr>");
                s.Append("</table></section>");
            }
            s.Append("<section><h2>Sistema e verifiche</h2><p>" + E(r.Windows) + " · " + E(r.CpuName) + " · " + r.Logical + " processori logici</p><ul>");
            if (r.Days >= 0) s.Append("<li>Giorni dall’ultimo avvio · " + r.Days + "</li>");
            s.Append("<li>Coda media CPU · " + (r.Queue < 0 ? "n.d." : r.Queue.ToString("0.#") + " thread") + "</li>");
            s.Append("<li>Memoria impegnata, picco rispetto al limite · " + App.Pc(r.Commit) + ". File di paging " +
                (!r.Paging.HasValue ? "non verificato" : r.Paging.Value ? "presente" : "non rilevato") + ".</li>");
            s.Append("<li>Grafica · " + E(r.Gpu) + " · Motore più attivo a fine misura " + App.Pc(r.GpuBusy) + " (lettura istantanea).</li>");
            foreach (var msg in r.Info) s.Append("<li>" + E(msg) + "</li>");
            s.Append("</ul></section>");
            if (r.Warnings.Count > 0)
            {
                s.Append("<section class='warn'><h2>Limiti della misura</h2>");
                foreach (var msg in r.Warnings) s.Append("<p>" + E(msg) + "</p>");
                s.Append("</section>");
            }
            s.Append("<footer><span>Dial AI EX " + E(r.Version) + " · " + E(r.Id.Substring(0,8)) +
                "</span><span>Rapporto locale · Nessuna impostazione modificata</span></footer></body></html>");
            return s.ToString();
        }
        static string Group(Work p)
        {
            return string.Equals(p.Group, "Altri processi", StringComparison.OrdinalIgnoreCase) ? App.Other : p.Group;
        }
        static void Leader(StringBuilder s, Work[] rows, string label, Func<Work,double> measure, Func<double,string> format)
        {
            var top = rows.Where(p => measure(p) >= 0).OrderByDescending(measure).FirstOrDefault();
            s.Append("<dt>" + E(label) + "</dt><dd>");
            if (top == null) s.Append("n.d.");
            else
            {
                double value = measure(top);
                int tied = rows.Count(p => measure(p) == value);
                s.Append("<span>" + (value > 0 ? Detail(top.Name) : "—"));
                if (value > 0 && tied > 1) s.Append(" (+" + (tied - 1) + " a pari merito)");
                s.Append("</span><b>" + E(format(value)) + "</b>");
            }
            s.Append("</dd>");
        }
        static void Leaders(StringBuilder s, string title, Work[] rows)
        {
            s.Append("<div><h3>" + E(title) + "</h3><dl>");
            Leader(s,rows,"CPU media",p => p.Mean,App.Pc);
            Leader(s,rows,"RAM privata di picco",p => p.PeakRamMiB,App.Ram);
            Leader(s,rows,"I/O medio",p => p.IoMiBs,App.Rate);
            s.Append("</dl></div>");
        }
        static void ProcessLeaders(StringBuilder s, Report r)
        {
            var rows = r.Processes.Where(p => Group(p) != App.Self).ToArray();
            if (rows.Length == 0) return;
            s.Append("<section><h2>Processi con il consumo maggiore</h2><div class='leaders'>");
            Leaders(s,"Tutti i gruppi",rows);
            Leaders(s,"Senza agenti",rows.Where(p => Group(p) == App.Other).ToArray());
            s.Append("</div><p class='sub'>Entrambe le viste escludono Dial AI EX. La seconda esclude anche ChatGPT, Codex e i loro discendenti. Il confronto usa solo le misure disponibili.</p>");
            s.Append("<p class='sub'>L’I/O medio somma letture e scritture su file, rete e dispositivi. La quota relativa ai singoli dischi non è ricavabile da questo valore.</p></section>");
        }
        static string Category(Work p)
        {
            return string.IsNullOrWhiteSpace(p.Category) ? ProcessCategory.Legacy : p.Category;
        }
        static string CategoryStyle(string category)
        {
            if (category == ProcessCategory.Review) return "review";
            if (category == ProcessCategory.Windows) return "system";
            if (category == ProcessCategory.Microsoft || category == ProcessCategory.Signed) return "signed";
            return "";
        }
        static string Detail(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "n.d." : E(value);
        }
        static void ProcessTable(StringBuilder s, Report r)
        {
            s.Append("<article class='processes'><h2>Processi per uso medio della CPU</h2>");
            if (r.Processes.Count == 0)
            {
                s.Append("<p>Nessun processo registrato in questa scansione.</p></article>");
                return;
            }
            var counts = r.Processes.GroupBy(Category).ToDictionary(g => g.Key, g => g.Count());
            s.Append("<div class='categories'>");
            foreach (var pair in counts.OrderByDescending(c => c.Key == ProcessCategory.Review).ThenByDescending(c => c.Value))
                s.Append("<span class='category " + CategoryStyle(pair.Key) + "'>" + E(pair.Key) + " · " + pair.Value + "</span>");
            s.Append("</div><p class='sub'>I conteggi si riferiscono alle righe della tabella. Il gruppo indica il rapporto con gli agenti. Le istanze indicano il massimo osservato contemporaneamente.</p>");
            if (counts.ContainsKey(ProcessCategory.Legacy))
                s.Append("<p class='sub'>Per le righe con dati precedenti avvia una nuova scansione per verificare l’origine.</p>");
            s.Append("<p>La firma da sola non stabilisce se un file contiene malware. Per un programma che non riconosci, esegui una scansione del file con l’antivirus del PC.</p>");
            int review;
            if (counts.TryGetValue(ProcessCategory.Review, out review))
                s.Append("<input type='checkbox' id='review-only' aria-controls='process-list'><label for='review-only'>Solo da verificare (" + review + ")</label>");
            s.Append("<input type='checkbox' id='without-agents' aria-controls='process-list'><label for='without-agents'>Senza agenti</label>");
            s.Append("<table id='process-list'><thead><tr><th>Processo e gruppo</th><th>Categoria e motivo</th><th>Firma ed editore</th><th>CPU media</th><th>RAM privata di picco</th><th>I/O medio</th></tr></thead><tbody>");
            foreach (var p in r.Processes.OrderByDescending(p => p.Mean))
            {
                var category = Category(p);
                var group = Group(p);
                var style = CategoryStyle(category) + (group == App.Other ? " outside" : "");
                s.Append("<tr class='" + style + "'><td>" + E(p.Name) + "<span class='sub'>" + Detail(group) + "</span><span class='sub'>Istanze · " + p.MaxCount + "</span></td>");
                s.Append("<td><span class='category'>" + E(category) + "</span>");
                if (!string.IsNullOrWhiteSpace(p.Reason)) s.Append("<span class='sub'>" + E(p.Reason) + "</span>");
                if (!string.IsNullOrWhiteSpace(p.Location)) s.Append("<span class='sub'>Posizione · " + E(p.Location) + "</span>");
                s.Append("</td><td data-label='Firma ed editore'>" + Detail(p.Signature) + "<span class='sub'>" + Detail(p.Publisher) + "</span></td>");
                s.Append("<td data-label='CPU media'>" + App.Pc(p.Mean) + Bar(p.Mean) + "<span class='sub'>Picco " + App.Pc(p.Peak) + "</span></td>");
                s.Append("<td data-label='RAM privata di picco'>" + E(App.Ram(p.PeakRamMiB)) + "</td>");
                s.Append("<td data-label='I/O medio'>" + E(App.Rate(p.IoMiBs)) + "<span class='sub'>Lettura " + E(App.Rate(p.ReadMiBs)) +
                    "</span><span class='sub'>Scrittura " + E(App.Rate(p.WriteMiBs)) + "</span></td></tr>");
            }
            s.Append("</tbody></table></article>");
        }
        static void TemperatureTable(StringBuilder s,TemperatureReport log)
        {
            s.Append("<article><h2>Temperature</h2><p>"+E(log.Summary())+"</p>");
            s.Append("<p class='sub'>Ultima lettura dei sensori principali · "+log.Frames+
                " campioni. Minimo, media e massimo sono calcolati sui soli valori disponibili per ciascun sensore.</p>");
            if(log.Sensors.Count>0)
            {
                s.Append("<table><thead><tr><th>Componente</th><th>Dispositivo e sensore</th><th>Ultima</th><th>Min</th><th>Media</th><th>Max</th><th>Letture</th></tr></thead><tbody>");
                foreach(var t in log.Sensors)
                    s.Append("<tr><td>"+E(t.Part)+"</td><td>"+E(t.Device)+" · "+E(t.Sensor)+"<br><span class='sub'>"+
                        E(t.Source)+"</span></td><td>"+Thermal.Format(t.Current)+"</td><td>"+Thermal.Format(t.Min)+
                        "</td><td>"+Thermal.Format(t.Mean)+"</td><td>"+Thermal.Format(t.Max)+"</td><td>"+t.Count+"</td></tr>");
                s.Append("</tbody></table>");
            }
            if(Enumerable.Range(0,3).Any(i=>!log.Value(i).HasValue))
                s.Append("<p class='sub'>n.d. indica che il sensore principale non era leggibile alla fine della misura. Apri Temperature → Configura sensori per verificare la configurazione.</p>");
            foreach(var note in log.Notes) s.Append("<p class='sub'>"+E(note)+"</p>");
            s.Append("</article>");
        }
    }
}
