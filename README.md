# Scopri Rallentamento EX

Diagnostica locale delle prestazioni per Windows. Misura il carico, distingue i processi avviati da ChatGPT e Codex e permette di chiudere una singola istanza dopo la conferma. Il registro conserva le prove e gli interventi.

[Scarica la versione 1.1.0](https://github.com/educationresempio-alt/Scopri-Rallentamento-EX/releases/tag/v1.1.0) · [Registro tecnico](docs/INTERVENTI.md)

![Schermata di analisi con dati simulati](docs/anteprima.png)

*Esempio realizzato con dati simulati.*

## Installazione

La versione 1.1.0 è destinata a Windows 10 e 11 x64 con .NET Framework 4.8 o successivo. Installazione, aggiornamento dalla 1.0.0 e disinstallazione sono stati verificati su Windows 11 Pro x64.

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

## Come chiudere un processo

1. Esegui una nuova scansione nell'app e seleziona la riga del programma. **Termina processo…** apre il dettaglio. La scansione da sola non chiude nulla.
2. Scegli una singola istanza. Confronta il PID (identificativo del processo), l'ora di avvio, la CPU media e quella dell'ultimo intervallo. Le percentuali appartengono alla scansione. Se è passato del tempo, ripeti la misura.
3. Salva il lavoro. Preferisci **Chiedi chiusura** quando il programma ha una finestra. Se compare una richiesta di salvataggio, rispondi nella finestra del programma. EX non passa automaticamente alla terminazione forzata.
4. Se occorre interrompere il processo, scegli **Termina processo** e conferma dopo aver ricontrollato nome, PID e ora di avvio. **La terminazione forzata può far perdere il lavoro non salvato.** EX invia il comando solo all'istanza scelta. L'app interessata potrebbe a sua volta chiudere altre finestre o riavviare il processo.
5. Controlla l'esito nel **Registro** e ripeti la scansione. Se la chiusura richiede tempo, la voce indica che la richiesta è stata inviata e l'uscita resta da verificare.

Blender, ChatGPT, Codex e i processi riconosciuti come avviati dagli agenti richiedono un'autorizzazione aggiuntiva per la singola istanza. La selezione della casella da sola non interrompe nulla. L'autorizzazione si azzera quando cambi selezione.

La gestione è disponibile solo per le istanze con attività CPU misurata ancora presenti nell'ultimo campione della scansione corrente. I rapporti ricaricati dal disco, inclusi quelli della versione precedente, restano in sola lettura. Prima dell'azione EX ricontrolla identità, utente e sessione. Blocca componenti di Windows, processi critici, RustDesk, EX e identità non verificabili. Non richiede elevazione. Se il programma è già uscito o l'identificativo è stato riutilizzato, ripeti la scansione.

## Come leggere i risultati

- **CPU** · La percentuale si riferisce all’intera capacità logica del PC. Le medie sono pesate sulla durata effettiva di ogni intervallo. Con Windows sotto carico una scansione può durare più del tempo selezionato.
- **Origine** · A ogni campione l’app ricostruisce i legami dai processi attivi. Riconosce i nomi ChatGPT, codex e codex-*. Un genitore già chiuso può impedire il riconoscimento del gruppo. I processi molto brevi possono lasciare una quota senza attribuzione. La categoria diagnostica comprende il processo dell’app. I servizi WMI sono conteggiati separatamente.
- **Indicatori** · L’app richiama l’attenzione su CPU o disco attivi mediamente almeno all’85%, RAM disponibile sotto il 10% o memoria impegnata almeno al 90% del limite. Queste soglie orientano la verifica. Un picco isolato non identifica necessariamente la causa.
- **Contesto** · L’uso della GPU è la lettura finale del motore più attivo. Il conteggio delle voci di avvio può includere elementi disabilitati. Gli eventi riguardano memoria, grafica, dischi e segnalazioni hardware degli ultimi 30 giorni, fino a 200 voci. I dati mancanti sono indicati come `n.d.` o con un avviso.

## Registro e riservatezza

**Apri cartella locale** mostra `%LOCALAPPDATA%\Scopri Rallentamento EX`. L’app salva `registro.jsonl` e i rapporti HTML e JSON nella sottocartella `Rapporti`. Il registro mostra in ordine inverso le ultime 300 voci e conserva le precedenti nel file. La disinstallazione da **Impostazioni → App** mantiene queste informazioni.

I rapporti contengono nomi di programmi, metriche, modelli hardware, lettere dei volumi e riepiloghi di eventi. Solo il registro locale degli interventi riporta anche PID e orario di avvio per identificare l'istanza scelta. Le note sono testo libero. Evita di inserire password o altri segreti. L’app non invia dati in rete. Rivedi sempre i file prima di condividerli.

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

I test usano dati simulati e cartelle isolate in `build`. Il test dei comandi crea due copie temporanee del solo eseguibile di prova. Verifica che il primo pulsante di terminazione agisca su una sola copia e che l'altra riceva la richiesta di chiusura normale. I processi di prova si chiudono anche in caso di interruzione del collaudo. Per i test grafici serve una sessione desktop Windows.
