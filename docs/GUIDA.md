# Guida a Dial AI EX

[Pagina del progetto](../README.md) · [Scarica l’installer MSI](https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/Dial-AI-EX.msi) · [Scarica la versione portatile](https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/Dial-AI-EX.exe)

| Cosa vuoi fare? | Dove andare |
|---|---|
| Iniziare a usare l’app | [Installazione](#installazione) · [Prima scansione](#come-verificare-un-rallentamento) |
| Leggere le temperature | [Monitoraggio](#temperature-di-cpu-scheda-madre-e-gpu) · [Lettura automatica](#lettura-automatica-di-cpu-e-scheda-madre) · [Valori mancanti](#se-compare-nd) |
| Capire un rallentamento | [Programmi più attivi](#come-trovare-il-programma-che-pesa-di-più) · [Indicatori e soglie](#come-leggere-i-risultati) |
| Gestire un programma | [Firma e provenienza](#come-controllare-un-processo) · [Chiusura di un processo](#come-chiudere-un-processo) |
| Consultare i dati o automatizzare una misura | [Registro e riservatezza](#registro-e-riservatezza) · [PowerShell](#uso-da-powershell) · [Compilazione](#compilazione-e-test) |

## Installazione

**Dial AI EX** è il nuovo nome di Dial EX, in precedenza Scopri Rallentamento EX. Il cambio di nome non aggiunge servizi di intelligenza artificiale. L’analisi continua a essere eseguita sul PC.

La versione 2.5.0 è destinata a Windows 10 e 11 x64 con .NET Framework 4.8 o successivo. Chiudi la versione precedente e avvia **Dial-AI-EX.msi**. Il programma di installazione sostituisce il collegamento nel menu Start. I rapporti HTML già salvati conservano il nome e la grafica originali. Se usi già **Dial EX - Sensori**, puoi mantenere quel servizio per la lettura automatica.

| File della release | Uso |
|---|---|
| `Dial-AI-EX.msi` | Installa per l’utente corrente e aggiunge il collegamento al menu Start. |
| `Dial-AI-EX.exe` | Avvia la versione portatile senza installazione. |
| [Scarica `SHA256SUMS.txt`](https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/SHA256SUMS.txt) | Contiene le impronte SHA-256 dei due file. |

I pacchetti non hanno una firma digitale. Si può calcolare l’impronta con `Get-FileHash .\Dial-AI-EX.msi -Algorithm SHA256` e confrontarla con il file della stessa release. Se il PC richiede software firmato, seguire le procedure del proprio amministratore.

## Temperature di CPU, scheda madre e GPU

![Monitoraggio con dati simulati della CPU, della scheda madre e della GPU](temperature.png)

*Esempio con sensori simulati. I valori reali dipendono dal PC.*

Dial AI EX si apre direttamente su **Temperature** e avvia le letture. Ogni due secondi circa il grafico si aggiorna con i valori principali in °C. Restano visibili gli ultimi 60 campioni. Sposta il puntatore lungo il grafico per leggere l’ora e le temperature del campione più vicino. La tabella mostra per ogni sensore il dispositivo, la fonte, il valore attuale, il minimo, la media e il massimo dall'inizio della sessione.

- **Pausa** e **Riprendi** controllano il monitoraggio, che continua anche quando cambi scheda. **Azzera** cancella le statistiche in memoria e conserva i rapporti già salvati.
- **Avvia scansione** salva le temperature per la durata della prova, anche se la scheda è in pausa. Il rapporto HTML riporta il riepilogo per sensore. Il JSON include anche la sequenza delle temperature principali. La vista in tempo reale da sola non scrive un registro continuo sul disco.
- **Configura sensori** mostra lo stato del driver e i permessi della sessione. Qui trovi anche le licenze e i riferimenti ai sorgenti.

### Lettura automatica di CPU e scheda madre

Se i valori sono già presenti, puoi continuare subito. In caso di letture mancanti apri **Temperature → Configura sensori**.

1. Se compare **PawnIO assente**, scegli **Installa PawnIO** solo se hai il permesso di installare un driver sul PC. Dial AI EX controlla l’impronta SHA-256 e la firma dell’[installer ufficiale di PawnIO 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0) incluso in entrambi i pacchetti. Verifica l’editore **namazso.eu** nella richiesta di Windows e usa l’edizione standard firmata. Lascia disattivata l’opzione *Unrestricted*.
2. Con PawnIO attivo, scegli **Installa servizio** nella sezione **Lettura automatica**. Conferma l’installazione di **Dial AI EX - Sensori**. Questa operazione richiede i permessi di amministratore una volta per il PC. L’installer del servizio è incorporato in entrambe le versioni di Dial AI EX. I pacchetti di Dial AI EX sono privi di firma digitale. Prima dell’installazione verifica le impronte della release.
3. Attendi qualche secondo. Controlla **CPU Package** o **Tctl/Tdie** per il processore e **System** o **Motherboard** per la scheda madre. **Rileva di nuovo** aggiorna le fonti e avvia le letture anche se erano in pausa. A ogni nuova apertura l’app cerca il servizio senza chiedere conferme.

![Configurazione su un sistema di esempio con driver attivo](sensori.png)

Se preferisci usare il lettore per una sola sessione, puoi scegliere **Autorizza lettore** senza installare il servizio. Il pulsante **Scollega lettore** chiude il lettore temporaneo, che altrimenti si arresta con Dial AI EX.

### Come funziona il servizio

Windows avvia **Dial AI EX - Sensori** con l’account di sistema per poter accedere al driver. Dial AI EX conserva i normali permessi dell’utente. Il servizio legge CPU e scheda madre solo quando riceve una connessione locale e rilascia l’accesso all’hardware dopo otto secondi di inattività. La GPU viene letta direttamente dall’app. Il servizio non esegue scansioni dei processi e non scrive rapporti. Le scansioni da terminale possono usare lo stesso servizio.

Il servizio espone un [canale di sola lettura](https://learn.microsoft.com/en-us/windows/win32/ipc/named-pipe-security-and-access-rights) agli utenti interattivi locali del PC. Anche altri programmi locali con questi permessi possono leggere le misure. Dial AI EX verifica il processo del servizio tramite [Windows](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/nf-winsvc-queryservicestatusex) prima di accettare i valori. Se il servizio non è raggiungibile l’app mantiene disponibili le altre fonti e riprova.

Per disattivare questa modalità per l’intero PC, rimuovi **Dial AI EX - Sensori** da **Impostazioni → App**. La disinstallazione dell’app principale per il singolo utente lascia installato il servizio condiviso.

Il [driver PawnIO](https://pawnio.eu/) è facoltativo e condiviso a livello di sistema. Resta disponibile anche dopo la disinstallazione di Dial AI EX. Per rimuoverlo separatamente usa **Impostazioni → App → PawnIO**, dopo aver controllato se serve ad altri programmi. Se il driver risulta inattivo, verifica l’esito dell’installer e le indicazioni di Windows. Dial AI EX non modifica le protezioni di Windows né la velocità delle ventole.

### Se compare n.d.

Il lettore integrato [LibreHardwareMonitorLib 0.9.6](https://www.nuget.org/packages/LibreHardwareMonitorLib/0.9.6) rileva i dispositivi supportati di ogni PC. [Alcuni sensori richiedono privilegi aggiuntivi](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor#administrator-rights). La lettura può restare indisponibile se il firmware non espone la sonda o se manca il supporto per il controller.

Dial AI EX cerca anche i dati WMI di LibreHardwareMonitor e OpenHardwareMonitor, le [zone termiche ACPI](https://learn.microsoft.com/en-us/windows-hardware/drivers/bringup/acpi-defined-devices) con un nome riconoscibile e i [valori esportati da HWiNFO Gadget](https://docs.rainmeter.net/tips/hwinfo/). Per quest’ultima fonte abilita la condivisione delle sonde in HWiNFO. Dial AI EX considera solo nomi e unità riconoscibili, con aggiornamento della chiave di registro negli ultimi 12 secondi.

La scheda CPU dà priorità alla misura interna rispetto al socket. Chipset, regolatori di tensione e punto caldo della GPU hanno righe distinte. A parità di priorità viene mostrato il sensore più caldo. Le zone anonime, le sonde numerate senza indicazione del componente e le distanze dal limite termico non diventano temperature principali.

## Come verificare un rallentamento

1. Apri **Analisi**, scegli 30 o 60 secondi e premi **Avvia scansione**. Continua a lavorare durante la misura.
2. Osserva la CPU media e il picco, la RAM minima disponibile e l’attività media del disco più occupato. Seleziona un quadrante o premi **Alt+1** per la CPU totale, **Alt+2** per la CPU senza agenti e Dial AI EX, **Alt+3** per la RAM disponibile o **Alt+4** per il disco più attivo in ciascun intervallo. Passa il puntatore sul grafico per leggere il valore. Il filtro **Fuori dagli agenti** lascia visibile il carico complessivo nelle schede superiori.
3. Apri **Rapporto HTML** per il grafico, i dischi, la memoria impegnata, le voci di avvio, la GPU e una selezione di eventi di sistema. Funziona anche senza connessione.
4. In **Registro** annota l’osservazione, l’intervento eseguito o il ripristino. Puoi cercare per data, tipo o testo. L’app registra in automatico verifiche, avvisi, proposte ed esiti delle scansioni. Devi annotare tu le modifiche apportate fuori dall’app.
5. Ripeti la stessa prova con una sola variabile diversa. **Cronologia** mostra le ultime 100 scansioni. Cerca per data o risultato e scegli **Mostra analisi**. Il confronto con la precedente indica la variazione in punti percentuali.

<details>
<summary>Prima scansione e vista compatta</summary>

![Prima scansione di Dial AI EX](inizio.png)

![Analisi in una finestra ridotta con dati simulati](compatta.png)

</details>

## Come trovare il programma che pesa di più

La [guida Microsoft alle prestazioni di Windows](https://support.microsoft.com/it-it/windows/experience/performance-optimization/tips-to-improve-pc-performance-in-windows) suggerisce di controllare insieme CPU, memoria e disco. Se il PC rallenta, apri **Analisi** e scegli **Fuori dagli agenti** per concentrarti sulle applicazioni e sui servizi rimasti.

- Fai clic sull’intestazione **CPU**, **RAM max** o **I/O** per ordinare i gruppi. Ripeti per invertire l’ordine. I dati mancanti restano in fondo. Con **Ctrl+F** cerca un nome, un editore, una categoria o un’origine. **Esc** nel campo cancella la ricerca.
- **RAM max** è il picco di [memoria fisica privata](https://learn.microsoft.com/en-us/windows/win32/memory/memory-performance-information) del gruppo. Per ogni campione Dial AI EX somma le istanze attive insieme, poi tiene il valore più alto. Confrontalo con il minimo di RAM disponibile.
- **I/O** indica la velocità media di lettura e scrittura sull’intera scansione, per esempio in MiB/s. **Dettagli** mostra le due direzioni separatamente. I [contatori di processo di Windows](https://learn.microsoft.com/en-us/previous-versions/aa394323%28v%3Dvs.85%29) comprendono anche rete e dispositivi. Per valutare un possibile problema di disco, confronta l’I/O con il tempo di attività e la latenza del disco e ripeti la misura quando il lavoro in corso è terminato.
- Nel rapporto HTML confronta **Tutti i gruppi** e **Senza agenti** per vedere chi ha usato più CPU, RAM e I/O. Entrambi i riepiloghi escludono Dial AI EX. Nella tabella puoi combinare **Solo da verificare** e **Senza agenti** anche offline. Per ottenere le nuove misure sui programmi presenti in un vecchio rapporto, esegui una nuova scansione.

## Come controllare un processo

Avvia una nuova scansione e seleziona **Da verificare**. Apri **Dettagli** per leggere il motivo, la firma digitale, il nome dell’editore e la posizione. Il menu **Tutte le categorie** permette anche di isolare i processi avviati dagli agenti o esterni a quel gruppo. Il filtro del rapporto HTML funziona offline.

![Dettagli di un eseguibile dimostrativo](verifica.png)

| Categoria | Cosa ha rilevato Dial AI EX |
|---|---|
| Windows | Percorso nella cartella Windows e firma Microsoft verificata con controllo della radice, oppure il processo System riservato al kernel. |
| Microsoft | Firma e radice Microsoft confermate per un file fuori dalla cartella Windows. |
| App firmata | Windows ha verificato la firma e identificato l’editore. |
| App in pacchetto | L’eseguibile senza firma individuale si trova nella cartella del pacchetto registrato per il processo. Dial AI EX non verifica la firma del pacchetto. |
| Servizio | Il processo era associato a un servizio in esecuzione. Il file non era accessibile per la verifica. Anche i programmi di terze parti possono registrare servizi. |
| Da verificare | Firma assente, errore di integrità, cartella temporanea o nome di sistema in un contesto insolito. Anche programmi legittimi possono rientrare in questa categoria. |
| Non verificabile | Percorso, firma o editore non confermabili con i dati disponibili. Può trattarsi di un processo protetto o già terminato. |
| Dial AI EX | L’app che esegue la diagnosi, le altre istanze dello stesso eseguibile riconosciute dal percorso e i lettori di sensori identificati dall’app. |
| Dati precedenti | La scansione salvata non contiene informazioni sulla firma. Per ottenerle serve una nuova scansione. |

La categoria descrive le prove disponibili sul file al momento della scansione. **Un file senza firma non dimostra un’infezione e una firma valida non esclude un malware.** La verifica locale usa [WinVerifyTrust](https://learn.microsoft.com/en-us/windows/win32/api/wintrust/nf-wintrust-winverifytrust), le firme incorporate e i cataloghi presenti sul PC. Il programma non richiede verifiche di revoca online. La classificazione riguarda il file su disco e lascia inalterate le protezioni sulla chiusura dei processi.

**Dettagli → SHA-256** calcola localmente l’impronta dell’eseguibile della scansione corrente. Incolla le 64 cifre esadecimali pubblicate dall’editore per la stessa versione e confrontale. Puoi annullare il calcolo o copiare il risultato. Una corrispondenza con un [hash SHA-256 di riferimento](https://learn.microsoft.com/it-it/powershell/module/microsoft.powershell.utility/get-filehash) aiuta a verificare l’integrità del file. La sicurezza dipende anche dall’affidabilità della fonte.

**Controlla con antivirus** richiede conferma per un solo file locale della scansione corrente, fino a 64 MiB. Dial AI EX ricontrolla l’identità e i metadati del file prima di passarne il contenuto al [provider antimalware AMSI di Windows](https://learn.microsoft.com/en-us/windows/win32/api/amsi/nf-amsi-amsiscanbuffer). Registra nome ed esito nel registro locale. Il controllo può risultare indisponibile o non conclusivo. Per approfondire, usa **Mostra file** e avvia l’analisi dal menu del tasto destro, come illustrato nella [guida Microsoft](https://support.microsoft.com/it-it/windows/experience/scan-an-item-with-windows-security). La scansione delle prestazioni non avvia il controllo AMSI.

Vengono elencati anche i processi presenti nell’ultimo campione con CPU media arrotondata a zero. La tabella distingue file con lo stesso nome quando i percorsi rilevati sono diversi. I conteggi indicano gruppi di processi. Un processo molto breve può sfuggire alla misura.

## Come chiudere un processo

1. In **Analisi**, seleziona la riga del programma e premi **Termina processo…**. Si apre l’elenco delle istanze. L’apertura della finestra non chiude alcun programma.
2. Controlla il PID (identificativo del processo) e l’ora di avvio. In una scansione appena eseguita puoi confrontare anche le percentuali CPU. Da un rapporto salvato Dial AI EX cerca i processi attivi adesso con lo stesso nome. Potrebbero essere programmi diversi da quello misurato. Controlla il percorso e seleziona il PID anche quando compare una sola riga.
3. Salva il lavoro. Preferisci **Chiedi chiusura** quando il programma ha una finestra. Se compare una richiesta di salvataggio, rispondi nella finestra del programma. Dial AI EX non passa automaticamente alla terminazione forzata.
4. Se occorre interrompere il processo, scegli **Termina processo** e conferma dopo aver ricontrollato nome, PID e ora di avvio. **La terminazione forzata può far perdere il lavoro non salvato.** Dial AI EX invia il comando solo all'istanza scelta. L'app interessata potrebbe a sua volta chiudere altre finestre o riavviare il processo.
5. Controlla l'esito nel **Registro** e ripeti la scansione. Se la chiusura richiede tempo, la voce indica che la richiesta è stata inviata e l'uscita resta da verificare.

Blender, ChatGPT, Codex e i processi riconosciuti come avviati dagli agenti richiedono un'autorizzazione aggiuntiva per la singola istanza. L'attivazione dell'interruttore da sola non interrompe nulla. L'autorizzazione si azzera quando cambi selezione.

Anche i processi con CPU allo 0% possono essere attivi. Per la scansione corrente Dial AI EX usa le istanze presenti nell’ultimo campione. I rapporti salvati restano invariati e non contengono PID utilizzabili per la chiusura. Prima di agire Dial AI EX ricontrolla identità, percorso se disponibile, utente e sessione. Blocca componenti di Windows, processi critici, RustDesk, Dial AI EX e identità non verificabili. Non richiede elevazione. Per uscire da Dial AI EX usa la **X** della finestra.

## Come leggere i risultati

- **CPU** · La percentuale si riferisce all’intera capacità logica del PC. Le medie sono pesate sulla durata effettiva di ogni intervallo. Con Windows sotto carico una scansione può durare più del tempo selezionato.
- **Origine** · A ogni campione l’app ricostruisce i legami dai processi attivi. Riconosce i nomi ChatGPT, codex e codex-*. Un genitore già chiuso può impedire il riconoscimento del gruppo. I processi molto brevi possono lasciare una quota senza attribuzione. La categoria diagnostica comprende il processo dell’app e il lettore di temperature collegato. I servizi WMI sono conteggiati separatamente.
- **Indicatori** · L’app richiama l’attenzione su CPU o disco attivi mediamente almeno all’85%, RAM disponibile sotto il 10% o memoria impegnata almeno al 90% del limite. Queste soglie orientano la verifica. Un picco isolato non identifica necessariamente la causa.
- **Contesto** · L’uso della GPU è la lettura finale del motore più attivo. Il conteggio delle voci di avvio può includere elementi disabilitati. Gli eventi riguardano memoria, grafica, dischi e segnalazioni hardware degli ultimi 30 giorni, fino a 200 voci. I dati mancanti sono indicati come `n.d.` o con un avviso.

## Registro e riservatezza

![Registro dimostrativo con una nota, un intervento e una verifica](registro.png)

**Cartella dati** apre l’archivio in uso. Per le nuove installazioni si trova in `%LOCALAPPDATA%\Dial AI EX`. Se è vuoto, l’app cerca prima l’archivio di Dial EX e poi quello di Scopri Rallentamento EX. Usa il primo archivio con dati senza spostare i file. Il registro è in `registro.jsonl` e i rapporti HTML e JSON nella sottocartella `Rapporti`. Il registro mostra in ordine inverso le ultime 300 voci e conserva le precedenti nel file. La disinstallazione da **Impostazioni → App** mantiene queste informazioni.

I rapporti contengono nomi di programmi, metriche, modelli hardware, lettere dei volumi e riepiloghi di eventi. Solo il registro locale degli interventi riporta anche PID e orario di avvio per identificare l'istanza scelta. Le note sono testo libero. Evita di inserire password o altri segreti. I controlli delle firme sono locali. I rapporti salvano categoria, motivo, tipo di cartella ed eventuale editore, senza il percorso completo dell’eseguibile. Il provider antivirus, quando lo attivi, può usare servizi cloud secondo le sue impostazioni. Rivedi sempre i file prima di condividerli.

## Uso da PowerShell

```powershell
$tool = (Resolve-Path .\Dial-AI-EX.exe).Path
$job = Start-Process -FilePath $tool -ArgumentList '--scan 30' -Wait -PassThru
$job.ExitCode
Start-Process -FilePath $tool -ArgumentList '--note "Ridotti i lavori simultanei da tre a uno"' -Wait
```

La durata da riga di comando va da 3 a 120 secondi. Il codice di uscita è 0 per il completamento, 1 per un errore e 2 per argomenti non validi.

## Compilazione e test

Su Windows x64 servono PowerShell, il compilatore C# di .NET Framework 4.8 e il runtime .NET 8 o 9. Dalla [radice del progetto](../README.md) esegui `.\Build.ps1 -Test`. L’output è in `dist`. La prima compilazione scarica i componenti dei sensori, le licenze e l’installer originale di PawnIO. Windows ne verifica la firma. WiX 5.0.2 viene usato anche per incorporare il pacchetto del servizio nella versione portatile. Gli script verificano le impronte SHA-256. Per omettere il pacchetto MSI dell’app principale usa `.\Build.ps1 -PortableOnly -Test`. La distribuzione incorpora le librerie originali senza modificarle. I riferimenti ai pacchetti, ai sorgenti e alle licenze sono disponibili in **Temperature → Configura sensori → Licenze e sorgenti**.

I test usano dati simulati e cartelle isolate in `build`. Il test dei comandi crea due copie temporanee del solo eseguibile di prova. Verifica che il primo pulsante di terminazione agisca su una sola copia e che l'altra riceva la richiesta di chiusura normale. I processi di prova si chiudono anche in caso di interruzione del collaudo. I test del lettore usano un processo con sonde simulate senza elevazione. Verificano i due installer incorporati senza avviarli e provano il servizio con dati simulati. I test grafici verificano anche il ridisegno dei pulsanti su una superficie che contiene già del testo. Serve una sessione desktop Windows.

[Torna alla pagina di Dial AI EX](../README.md) · [Registro tecnico](INTERVENTI.md)
