using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;

namespace ScopriEX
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
<title>Scopri Rallentamento EX · Rapporto locale</title><style>
*{box-sizing:border-box}body{margin:0 auto;max-width:1080px;padding:38px 28px;background:#f2f5f8;color:#162843;font:15px/1.5 'Segoe UI',sans-serif}
header,footer,.row{display:flex;align-items:center;justify-content:space-between;gap:14px;flex-wrap:wrap}
header{margin-bottom:28px;font-weight:650}b{color:#087864}header b{color:#fff;background:#0b796a;border-radius:6px;padding:4px 8px}
small,.tag{font-weight:600;letter-spacing:1.15px;text-transform:uppercase;font-size:11px;color:#49627a}
h1{font-size:30px;line-height:1.25;margin:6px 0 16px}h2{font-size:19px;margin:0 0 13px}p{margin:8px 0}
section,article{border:1px solid #dfe6ea;background:#fff;padding:22px;border-radius:14px;margin-bottom:16px;break-inside:avoid}
.hero{background:#122940;color:#fff;border:none}.hero small{color:#86e2cf}.hero p{color:#dae6ef}
.cards{display:grid;grid-template-columns:repeat(4,1fr);gap:12px}.cards section{padding:18px}
strong{font-size:28px;display:block;margin:4px 0}section div,footer,.sub{color:#506478;font-size:13px}
.plot{height:96px;display:flex;align-items:flex-end;gap:3px;background:linear-gradient(to bottom,#dee6ec 1px,transparent 1px);background-size:100% 25%;border-bottom:1px solid #bccbd5;margin:12px 0 6px}
.plot i{flex:1;background:#128575;border-radius:3px 3px 0 0}.plot i.hot{background:#db752d}
article{break-inside:auto;overflow:auto}table{width:100%;border-collapse:collapse;font-variant-numeric:tabular-nums}
td,th{text-align:right;font-size:14px;border-bottom:1px solid #e8edf1;padding:9px 7px;vertical-align:middle}
th{font-size:12px;color:#506478}td:first-child,th:first-child,td:nth-child(2),th:nth-child(2){text-align:left}
tr{break-inside:avoid}.bar{width:90px;background:#e6edef;border-radius:4px}.bar i{display:block;height:6px;background:#0b8474;border-radius:4px}
li{margin:7px 0}ul{padding-left:20px;margin-bottom:0}.warn{border-left:4px solid #dd792c}
@media(max-width:720px){body{padding:14px}.cards{grid-template-columns:1fr 1fr}.bar{display:none}strong{font-size:22px}h1{font-size:24px}section,article{padding:15px}}
@media print{body{background:white;padding:0;print-color-adjust:exact}article{overflow:visible}.cards{grid-template-columns:repeat(4,1fr)}}
</style><body><header><span>Scopri Rallentamento <b>EX</b></span><span class='sub'>");
            s.Append(E(App.Local(r.Started)) + " · " + r.Seconds.ToString("0.#") + " s di misura</span></header>");
            s.Append("<section class='hero'><small>Diagnosi locale</small><h1>" + E(r.Finding) + "</h1>");
            foreach (var a in r.Actions) s.Append("<p>" + E(a) + "</p>");
            s.Append("</section><div class='cards'>");
            s.Append(Card("CPU media", App.Pc(r.Cpu), "Picco " + App.Pc(r.Peak)));
            s.Append(Card("Altri processi", App.Pc(r.Other), "CPU fuori dal gruppo agenti e da EX"));
            s.Append(Card("RAM disponibile", App.Gb(r.Free), "Minimo su " + App.Gb(r.Memory)));
            s.Append(Card("Disco più attivo", App.Pc(r.Disk), r.Drives.Count == 0 ? "Nessun dato" : "Media · disco " + r.Drives.First().Name));
            s.Append("</div><section><div class='row'><h2>Carico della CPU</h2><span>" + r.Points.Count + " intervalli · arancio da 85%</span></div><div class='plot'>");
            double prev = 0;
            foreach (var p in r.Points)
            {
                s.Append("<i title='" + p.Seconds + " s · " + App.Pc(p.Cpu) + "' class='" + (p.Cpu >= 85 ? "hot" : "") +
                    "' style='height:" + Css(p.Cpu) + "%;flex-grow:" + Css(p.Seconds - prev) + "'></i>");
                prev = p.Seconds;
            }
            s.Append("</div><div class='row'><span>0 s</span><span>" + r.Seconds.ToString("0.#") + " s</span></div>");
            s.Append("<p>App ChatGPT e Codex <b>" + App.Pc(r.Direct) + "</b> · Processi discendenti <b>" + App.Pc(r.Child) +
                "</b> · Altri <b>" + App.Pc(r.Other) + "</b> · EX <b>" + App.Pc(r.Diagnostic) + "</b> · Non attribuita <b>" + App.Pc(r.Unknown) + "</b></p>");
            s.Append("<p class='sub'>Il gruppo dipende dai processi ancora visibili. Le percentuali sono riferite alla capacità totale. Arrotondamenti e letture non simultanee possono produrre piccoli scarti.</p></section>");
            if (r.Temperatures!=null) TemperatureTable(s,r.Temperatures);
            if (previous != null)
            {
                s.Append("<section><h2>Confronto con la scansione precedente</h2><p>" + E(r.Compare(previous)) + "</p>");
                s.Append("<p class='sub'>Confronta prove con lo stesso carico e durata simile. La differenza da sola non dimostra l’efficacia di un intervento.</p></section>");
            }
            s.Append("<article><h2>Processi per uso medio della CPU</h2><table><thead><tr><th>Nome</th><th>Gruppo</th><th>Max istanze</th><th>Media</th><th></th><th>Picco</th></tr></thead><tbody>");
            foreach (var p in r.Processes.Take(25))
                s.Append("<tr><td>" + E(p.Name) + "</td><td>" + E(p.Group) + "</td><td>" + p.MaxCount + "</td><td>" + App.Pc(p.Mean) +
                    "</td><td>" + Bar(p.Mean) + "</td><td>" + App.Pc(p.Peak) + "</td></tr>");
            s.Append("</tbody></table><p class='sub'>Fino a 25 gruppi per nome e origine. Le istanze sono il massimo osservato contemporaneamente.</p></article>");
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
            s.Append("<footer><span>Scopri Rallentamento EX " + E(r.Version) + " · " + E(r.Id.Substring(0,8)) +
                "</span><span>Rapporto locale · Nessuna impostazione modificata</span></footer></body></html>");
            return s.ToString();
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
                s.Append("<p class='sub'>n.d. indica che il sensore principale non era leggibile alla fine della misura. Apri Temperature → Guida sensori per verificare la configurazione.</p>");
            foreach(var note in log.Notes) s.Append("<p class='sub'>"+E(note)+"</p>");
            s.Append("</article>");
        }
    }
}
