# Scopri Rallentamento EX

Diagnostica locale delle prestazioni per Windows. Misura il carico mentre il PC rallenta, distingue i processi avviati da ChatGPT e Codex e conserva un registro per confrontare i risultati dopo un intervento.

[Scarica la versione 1.0.0](https://github.com/educationresempio-alt/Scopri-Rallentamento-EX/releases/tag/v1.0.0) · [Registro tecnico](docs/INTERVENTI.md)

![Schermata di analisi con dati simulati](docs/anteprima.png)

*Esempio realizzato con dati simulati.*

## Installazione

La versione 1.0.0 è destinata a Windows 10 e 11 x64 con .NET Framework 4.8 o successivo. Il collaudo è stato eseguito su Windows 11 Pro x64.

| File della release | Uso |
|---|---|
| `Scopri-Rallentamento-EX.msi` | Installa per l’utente corrente e aggiunge il collegamento al menu Start. |
| `Scopri-Rallentamento-EX.exe` | Avvia la versione portatile senza installazione. |
| `SHA256SUMS.txt` | Contiene le impronte SHA-256 dei due file. |

I pacchetti non hanno una firma digitale. Si può calcolare l’impronta con `Get-FileHash .\Scopri-Rallentamento-EX.msi -Algorithm SHA256` e confrontarla con il file della stessa release. Se il PC richiede software firmato, seguire le procedure del proprio amministratore.

## Come verificare un rallentamento

1. Apri **Analisi**, scegli 30 o 60 secondi e premi **Avvia scansione**. Continua a lavorare durante la misura.
2. Osserva la CPU media e il picco, la RAM minima disponibile e l’attività media del disco più occupato. **Solo altri processi** filtra la tabella e lascia visibile il carico complessivo nelle schede superiori.
3. Apri **Rapporto HTML** per il grafico, i dischi, la memoria impegnata, le voci di avvio, la GPU e una selezione di eventi di sistema. Funziona anche senza connessione.
4. In **Registro** annota l’osservazione, l’intervento eseguito o il ripristino. Le verifiche, gli avvisi, le proposte e gli esiti delle scansioni vengono registrati automaticamente. Devi annotare tu le modifiche apportate fuori dall’app.
5. Ripeti la stessa prova con una sola variabile diversa. **Cronologia** mostra le ultime 100 scansioni. Il confronto con la precedente indica la variazione in punti percentuali.

L’applicazione legge i contatori di Windows su richiesta. Non termina processi, non cambia avvio, driver o memoria virtuale e non installa servizi o attività pianificate.

## Come leggere i risultati

- **CPU** · La percentuale si riferisce all’intera capacità logica del PC. Le medie sono pesate sulla durata effettiva di ogni intervallo. Con Windows sotto carico una scansione può durare più del tempo selezionato.
- **Origine** · A ogni campione l’app ricostruisce i legami dai processi attivi. Riconosce i nomi ChatGPT, codex e codex-*. Un genitore già chiuso può impedire il riconoscimento del gruppo. I processi molto brevi possono lasciare una quota senza attribuzione. La categoria diagnostica comprende il processo dell’app. I servizi WMI sono conteggiati separatamente.
- **Indicatori** · L’app richiama l’attenzione su CPU o disco attivi mediamente almeno all’85%, RAM disponibile sotto il 10% o memoria impegnata almeno al 90% del limite. Queste soglie orientano la verifica. Un picco isolato non identifica necessariamente la causa.
- **Contesto** · L’uso della GPU è la lettura finale del motore più attivo. Il conteggio delle voci di avvio può includere elementi disabilitati. Gli eventi riguardano memoria, grafica, dischi e segnalazioni hardware degli ultimi 30 giorni, fino a 200 voci. I dati mancanti sono indicati come `n.d.` o con un avviso.

## Registro e riservatezza

**Apri cartella locale** mostra `%LOCALAPPDATA%\Scopri Rallentamento EX`. L’app salva `registro.jsonl` e i rapporti HTML e JSON nella sottocartella `Rapporti`. Il registro mostra in ordine inverso le ultime 300 voci e conserva le precedenti nel file. La disinstallazione da **Impostazioni → App** mantiene queste informazioni.

I rapporti contengono nomi di programmi, metriche, modelli hardware, lettere dei volumi e riepiloghi di eventi. Le note sono testo libero. Evita di inserire password o altri segreti. L’app non invia dati in rete. Rivedi sempre i file prima di condividerli.

## Uso da PowerShell

```powershell
$tool = (Resolve-Path .\Scopri-Rallentamento-EX.exe).Path
$job = Start-Process -FilePath $tool -ArgumentList '--scan 30' -Wait -PassThru
$job.ExitCode
Start-Process -FilePath $tool -ArgumentList '--note "Ridotti i lavori simultanei da tre a uno"' -Wait
```

La durata da riga di comando va da 3 a 120 secondi. Il codice di uscita è 0 per il completamento, 1 per un errore e 2 per argomenti non validi.

## Compilazione e test

Su Windows x64 servono PowerShell, il compilatore C# di .NET Framework 4.8 e, per l’MSI, il runtime .NET 8 o 9. Dalla radice del progetto esegui `.\Build.ps1 -Test`. L’output è in `dist`. Il primo build dell’MSI scarica WiX 5.0.2 da NuGet e controlla la sua impronta SHA-256. Per compilare e provare il solo eseguibile senza scaricare WiX usa `.\Build.ps1 -PortableOnly -Test`.

I test usano dati simulati e cartelle isolate in `build`. Verificano calcoli, attribuzione, cancellazione, registro, confronto, generazione HTML e finestre. Per i test grafici serve una sessione desktop Windows.
