# Registro tecnico di Dial AI EX

La cronologia Git identifica le revisioni dei sorgenti. Il registro locale dell'app conserva misure e note di ciascun PC. Qui sono descritte le operazioni ripetibili senza dati personali.

## 12 dicembre 2026 · Diagnosi iniziale

| Operazione | Risultato e decisione |
|---|---|
| Inventario di processore, RAM, dischi, schede video, memoria virtuale e ultimo avvio | Usare la capacità logica effettiva della CPU come denominatore. Distinguere memoria fisica disponibile e memoria impegnata. |
| Rilevazione di CPU, memoria e processi attivi in un istante | Un solo picco non basta per individuare una causa. Campionare per un intervallo. |
| Prima misura dei tempi CPU per processo | I processi avviati durante la prova sfuggivano alla classificazione iniziale. Scartata la prima suddivisione per origine. |
| Ricostruzione delle parentele a ogni intervallo | Verificata la presenza di più elaborazioni simultanee lanciate da un agente. Separare app, discendenti, altri processi e costo dello strumento. |
| Misura indipendente di tempo inattivo, coda, disponibilità RAM e attività dei dischi | Saturazione CPU con margine di memoria e dischi poco impegnati. I tempi dei processi già terminati possono restare senza attribuzione. |
| Esame di driver grafici, eventi di sistema, avvio e paging | Distinguere una segnalazione storica o di configurazione da un collo di bottiglia misurato. |
| Proposta di ridurre il numero di lavori simultanei | Da provare a parità di carico. Nessun programma arrestato, nessun intervento su avvio, driver, riavvio o memoria. |

## 12 dicembre 2026 · Avvio del progetto

- Verificati strumenti locali, repository vuoto e accesso GitHub. Creato il repository privato e configurato il ramo principale.
- Recuperata la sequenza della diagnosi per il registro locale. Le voci ricostruite sono contrassegnate come tali.
- Scelti C# e Windows Installer per distribuire un'app desktop senza dipendenze di sviluppo sul PC da controllare.

## 12 dicembre 2026 · Sviluppo e collaudo della versione 1.0.0

| Fase | Intervento e verifica |
|---|---|
| Calcoli | Implementati tempi CPU normalizzati, medie pesate, verifica della data di nascita dei processi, attività e latenza dei dischi, margini di memoria e indicatori di attenzione. |
| Acquisizione | Aggiunte letture locali WMI, contatori di memoria e coda, GPU, volumi, voci di avvio e riepilogo di specifici eventi. Eseguita una prima prova sotto carico con salvataggio dei rapporti. |
| Persistenza | Aggiunti registro JSONL, note manuali, salvataggio HTML e JSON, selezione di una scansione passata, confronto con la precedente e comandi di scansione e annotazione. |
| Interfaccia | Costruite le schede Analisi, Registro e Cronologia. Risolto un conflitto fra il nome di un tipo di dati e il tipo grafico Point. Distinti gli elementi della prima apertura dai risultati. Controllate le anteprime con dati simulati. |
| Distribuzione | Creati icona, compilazione locale, pacchetto MSI per il profilo corrente, collegamento Start e impronte SHA-256. Nessuna firma digitale disponibile. |
| Prima installazione di prova | Windows Installer indicava una build storica in modalità compatibilità e impediva l'installazione. Sostituito il controllo della build con la verifica della versione principale nel registro. |
| Prima scansione installata | Rilevato un timeout WMI sotto carico. Estesa l'attesa per i contatori dei processi e aggiunto un nuovo tentativo in caso di timeout. |
| Verifiche automatiche | Superate 19 verifiche con dati sintetici, compresi riuso degli identificativi, campioni irregolari, separazione dei gruppi, dati mancanti, registro, annullamento, confronto, escaping HTML e schermate. |
| Verifiche sul PC | Completati due cicli di installazione, verifica del file e del collegamento, scansione, disinstallazione e controllo della conservazione del registro. Verificata la versione portatile con nota e scansione di 30 secondi. Controllati il confronto e l'avviso per campioni insufficienti. |
| Esito | Verificato il funzionamento su Windows 11 Pro x64. La diagnosi iniziale resta distinta da una correzione del carico, che richiede una prova controllata dopo un intervento. |

## 12 dicembre 2026 · Gestione dei processi nella versione 1.1.0

| Fase | Intervento e verifica |
|---|---|
| Attribuzione | Verificata la corrispondenza fra data di avvio di Windows e dato del contatore. Conservate in memoria le istanze dell'ultimo campione con le rispettive quote della CPU. I rapporti ricaricati non autorizzano azioni. |
| Selezione | Aggiunte la finestra con PID, avvio e percentuali per istanza e la scelta esplicita se più processi hanno lo stesso nome. |
| Protezioni | Verificati nome, avvio, utente, sessione e stato critico. I componenti protetti restano bloccati. Per Blender e gli agenti serve un consenso aggiuntivo valido per la sola istanza selezionata. |
| Intervento | Separate la chiusura normale e la terminazione forzata. La conferma è negativa per impostazione iniziale. La terminazione usa lo stesso handle di Windows verificato subito prima. Richieste, annullamenti ed esiti sono registrati sul PC. |
| Collaudo | Corretto un identificativo simulato incoerente che lasciava disattivato il comando nella prova grafica. Evidenziati i comandi disabilitati. Superate 43 verifiche. La conferma simulata fa parte solo del programma di test. |
| Isolamento | Utilizzate due istanze temporanee del programma di test per verificare la selezione, il rifiuto di un PID con data errata, l'annullamento, la terminazione di una sola istanza e la chiusura normale dell'altra. Nessun programma preesistente chiuso. |
| Pacchetto | Provati l'aggiornamento MSI dalla versione 1.0.0 alla 1.1.0, l'identità fra eseguibile installato e portatile, la scansione in sola lettura e la rimozione dell'installazione di prova. Conservati registro e rapporti precedenti. |

## 12 dicembre 2026 · Monitoraggio delle temperature nella versione 1.2.0

| Fase | Intervento e verifica |
|---|---|
| Compatibilità | Esaminate le fonti Windows e la libreria multimarche. Scartata la possibilità di attribuire una zona termica generica alla CPU o alla scheda madre. |
| Distribuzione | Incorporati LibreHardwareMonitorLib 0.9.6 x64 e dipendenze nell'eseguibile. Aggiunti controllo SHA-256, avvisi delle terze parti e riferimenti ai sorgenti. Nessuna installazione di driver. |
| Rilevamento | Lettura ricorsiva di CPU, sensori sulla scheda madre e GPU. Aggiunte le fonti WMI facoltative e il riconoscimento delle sole zone termiche identificate. Distinti i sensori ausiliari dai principali. |
| Interfaccia | Aggiunti grafico delle ultime 60 letture, statistiche per singolo sensore, pausa, ripresa, azzeramento e guida. Le letture in tempo reale e le scansioni condividono un lettore in background. |
| Registrazione | Aggiunti riepiloghi nel registro e nei rapporti HTML e dati per sensore nel JSON. Verificata la compatibilità con i rapporti precedenti. |
| Prove | Corretto il riconoscimento delle zone con nomi separati da punti. Superati 56 test con dati simulati e processi temporanei. Verificati con misure fisiche la temperatura GPU e il punto caldo. CPU e scheda madre non hanno fornito misure nell'ambiente di prova e sono state verificate con dati simulati. |
| Pacchetti | Eseguiti aggiornamento MSI dalla 1.1.0, scansione, controllo HTML e JSON, rimozione dell'installazione temporanea e verifica dell'EXE portatile con pausa, azzeramento e ripresa. |

## 12 dicembre 2026 · Dial EX 2.0.0

| Fase | Intervento e verifica |
|---|---|
| Identità | Rinominati applicazione, icona multirisoluzione, pacchetti, collegamento nel menu Start e rapporti HTML. Conservati l’indirizzo del repository e il codice di aggiornamento dell’installer. |
| Archivio | Le prime installazioni usano la cartella Dial EX. Un archivio precedente viene riutilizzato sul posto quando quello nuovo è vuoto. Provati entrambi i casi in cartelle isolate. |
| Analisi | Realizzati tema scuro, marchio, barra laterale adattiva, vista iniziale e quadranti. Aggiunti andamento della CPU e barre di carico per processo. Il puntatore sul grafico identifica un campione reale. |
| Temperature | Riorganizzati riepilogo, tabella e guida. Aggiunta la lettura simultanea dei tre valori sul grafico. Verificate le temperature con dati simulati per tutti i componenti e un sensore fisico della GPU. |
| Altre pagine | Aggiunti ricerca di note e scansioni, indicatori dei gruppi e comandi di chiusura distinti. Aggiornati finestre di dialogo, rapporto offline e stile di stampa. |
| Revisione grafica | Controllate le schermate prodotte con dati sintetici alle dimensioni normali e ridotte. Corretti testi troncati, misure delle colonne, suggerimenti nei campi vuoti e barre di scorrimento. |
| Prove automatiche | Il test di chiusura ora attende che Windows identifichi entrambe le istanze temporanee. Superate 64 verifiche, incluse ricerca, filtro, protezioni e gestione delle due sole istanze di prova. |
| Ripresa | Dopo un timeout isolato nel collaudo portatile, separate le sessioni di lettura. Una pausa breve sospende i campionamenti e lascia disponibile il lettore per quattro secondi. Verificati azzeramento e ripresa con pause brevi e lunghe. |
| Installazione e ripristino | Provato l’aggiornamento MSI dalla versione 1.2.0. Verificati collegamento nel menu Start, identità dell’EXE, scansione, rapporti HTML e JSON. Rimossa l’installazione di prova e controllata l’integrità dei rapporti precedenti e delle voci del registro. |

## 12 dicembre 2026 · Dial EX 2.1.0

| Fase | Intervento e verifica |
|---|---|
| Raggruppamento | Separati origine e categoria del file. Distinti gli eseguibili omonimi con percorsi diversi, controllando PID e istante di avvio. Inclusi i gruppi nell’ultimo campione anche con CPU a zero. Conservati i conteggi della CPU senza agenti e i vincoli sulla gestione dei processi. |
| Firme | Integrata la verifica locale delle firme incorporate e dei cataloghi di Windows. Individuati editore firmatario, radice Microsoft, cartella di sistema e situazioni da approfondire. Verifiche svolte dopo il campionamento CPU. |
| Compatibilità | Distinti i servizi registrati con file illeggibili dagli eseguibili di Windows verificati. Dopo la prima prova sono state aggiunte le identità dei pacchetti per evitare di trattare un’app registrata senza firma individuale come un programma sconosciuto. La firma del pacchetto non viene verificata. |
| Interfaccia | Aggiunte colonna Categoria, indicazione di editore o origine, conteggi, filtro rapido, dettagli, selezione del file in Esplora file e filtro HTML. I vecchi rapporti si aprono con l’indicazione Dati precedenti. Controllate le schermate normali e compatte con dati sintetici. |
| Antivirus | Aggiunta richiesta facoltativa al provider AMSI su un singolo file dopo conferma. Controllati identificativo, orari e dimensione del file. Esito registrato localmente. Nessuna analisi AMSI automatica dei processi. |
| Collaudo | Superate 91 verifiche automatiche. Eseguite verifiche separate su firme, cataloghi, registrazione dei pacchetti e file inaccessibili. Confermati un esito senza rilevazioni su un documento sintetico e il rifiuto dopo modifica. Provati i comandi di chiusura solo sulle due istanze create dai test. |
| Distribuzione e ripristino | Verificati aggiornamento MSI dalla versione 2.0.0, identità dell’eseguibile installato e di quello portatile, scansione locale, riepilogo delle categorie, assenza di percorsi completi nei dati salvati e conservazione dell’archivio. Rimossa l’installazione di prova. |

## 12 dicembre 2026 · Dial EX 2.2.0

| Fase | Intervento e verifica |
|---|---|
| Ricerca | Per rendere utile la diagnosi anche con poca CPU occupata, esaminate le [indicazioni Microsoft per l’analisi delle prestazioni](https://learn.microsoft.com/en-us/troubleshoot/windows-server/performance/troubleshoot-performance-problems-in-windows), i [contatori di processo](https://learn.microsoft.com/en-us/previous-versions/aa394323%28v%3Dvs.85%29) e [Process Explorer](https://learn.microsoft.com/en-us/sysinternals/downloads/process-explorer). Scelto di confrontare CPU, memoria, I/O e attività del disco, mantenendo separata la valutazione di sicurezza del file. |
| Misure | Aggiunti il picco di RAM privata residente delle istanze simultanee e le medie di lettura e scrittura sull’intera scansione. Separati i processi che riutilizzano un PID. Controllati il campione iniziale, i contatori mancanti o azzerati, le durate irregolari e le istanze brevi. |
| Disco | Dopo un controllo su dati reali, corretti i denominatori dei [contatori del disco](https://learn.microsoft.com/en-us/previous-versions/aa394308%28v%3Dvs.85%29) per misurare attività e latenza. Aggiunti suggerimenti sui maggiori consumi in presenza di pressione sulla memoria o attività elevata. Esplicitato che l’I/O include rete e dispositivi. |
| Interfaccia | Resi selezionabili i quattro grafici, con scorciatoie da tastiera e letture per intervallo. Aggiunti ricerca combinata con le categorie, ordinamento numerico, dati assenti in coda e azzeramento della selezione quando cambia l’ordine. Corretto il testo troncato nella vista compatta. Ricontrollate le anteprime con dati sintetici. |
| Rapporti | Aggiunti riepiloghi per risorsa con e senza agenti, filtri combinabili offline, resa per schermi piccoli e stampa. Controllati HTML e JSON, compresa la lettura delle scansioni precedenti senza inventare misure mancanti. |
| Integrità | Aggiunto il confronto facoltativo di un’impronta [SHA-256](https://learn.microsoft.com/it-it/powershell/module/microsoft.powershell.utility/get-filehash) su file locale della scansione corrente. Verifiche dell’identità prima e dopo la lettura, annullamento e copia esplicita. Controllati valore noto e rifiuto dei file cambiati. |
| Collaudo | Corretta la simulazione di zero byte scritti che inizialmente ne forniva quattro. Superate 111 verifiche automatiche. Riservate le prove di chiusura a due processi creati dai test. Eseguite due misure di confronto di 30 secondi senza intervenire sui programmi attivi. Risultati conservati sul solo PC in esame. |
| Distribuzione e ripristino | Verificati l’aggiornamento MSI dalla 2.1.0, l’identità degli eseguibili installato e portatile, il collegamento Start e la scansione dall’installazione. Rimossa la sola installazione di prova e verificata la conservazione di registro e rapporti. |

## 21 dicembre 2026 · Dial EX 2.3.0

| Fase | Intervento e verifica |
|---|---|
| Obiettivo e ricerca | Individuare i requisiti per leggere CPU e scheda madre su installazioni diverse. Verificati [LibreHardwareMonitorLib](https://www.nuget.org/packages/LibreHardwareMonitorLib/0.9.6), [privilegi di accesso](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor#administrator-rights), [driver PawnIO](https://pawnio.eu/) e significato delle [zone termiche ACPI](https://learn.microsoft.com/en-us/windows-hardware/drivers/bringup/acpi-defined-devices). Mantenuta la versione stabile della libreria. |
| Distribuzione del driver | Verificate firma, impronta e autorizzazione alla redistribuzione dell’[installer ufficiale 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0). Incorporato il file originale in entrambe le versioni. Il comando facoltativo di installazione controlla di nuovo firma e impronta prima di chiedere il consenso di Windows. Le scansioni standard non installano componenti. |
| Permessi | Aggiunto un lettore su richiesta che raccoglie soltanto i dati di CPU e scheda madre. Verificati identità dei due processi, collegamento locale, limiti dei messaggi, scollegamento e chiusura. Il programma principale conserva i propri permessi e continua a leggere la GPU. |
| Fonti | Aggiunte le zone ACPI identificate nella classe termica WMI e la lettura delle [esportazioni HWiNFO Gadget](https://docs.rainmeter.net/tips/hwinfo/) aggiornate. Provate conversioni da decimi di kelvin e gradi Fahrenheit, valori senza unità, zone anonime ed esportazioni obsolete. Distinte le sonde del socket dalle letture interne del processore. |
| Interfaccia | Sostituita la guida statica con Configura sensori. Verificate le schermate per driver assente, autorizzazione, lettore collegato e sessione amministrativa con dati simulati. Aggiunte la nuova rilevazione delle fonti e indicazioni pertinenti nel rapporto HTML. |
| Controllo dei processi | La prima prova identificava il lettore privo di firma come programma da verificare. Ora l’app riconosce l’istanza attiva associata al canale locale. Un programma omonimo resta distinto. Verificato il risultato su un rapporto successivo. |
| Collaudo | Superate 132 verifiche automatiche. Usati dati sintetici per i test e due processi temporanei per le prove di chiusura. Eseguite verifiche separate in sessione standard, poi con lettore autorizzato nelle versioni portatile e installata. Confermate le tre temperature principali, le sonde secondarie e l’uscita del lettore. Risultati specifici nel solo archivio locale. |
| Aggiornamento e ripristino | Verificati passaggio MSI dalla 2.2.0, corrispondenza degli eseguibili, collegamento Start, registrazione, disinstallazione e conservazione dei rapporti e delle righe di registro precedenti. Il driver facoltativo resta indipendente dall’app e può essere rimosso da Impostazioni di Windows. |

## 21 dicembre 2026 · Dial EX 2.4.0

| Fase | Intervento e verifica |
|---|---|
| Obiettivo | Aprire la scheda Temperature all’avvio e ottenere letture automatiche anche dopo la chiusura dell’app. Mantenuta la possibilità di usare il lettore temporaneo sulle postazioni prive di servizio. |
| Architettura | Creato un servizio facoltativo di sistema con un eseguibile dedicato, installabile con Windows Installer. Acquisisce CPU e scheda madre su richiesta e rilascia l’hardware dopo otto secondi di inattività. La GPU continua a essere letta dal processo utente. |
| Accesso | Configurato un [canale locale in sola lettura](https://learn.microsoft.com/en-us/windows/win32/ipc/named-pipe-security-and-access-rights) per gli utenti interattivi ed escluso l’accesso dalla rete. Confrontato il [PID del server del canale](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getnamedpipeserverprocessid) con quello del [servizio in esecuzione](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/nf-winsvc-queryservicestatusex). Escluso il servizio dai comandi di chiusura. |
| Distribuzione | Integrato il pacchetto del servizio con verifica SHA-256 nell’eseguibile portatile e in quello distribuito con l’MSI. Corretto l’ambito delle variabili dello script di compilazione per conservare i parametri del compilatore. Aggiunti installazione facoltativa, stato e accesso alla gestione delle app da Configura sensori. |
| Verifica | Superate 141 verifiche automatiche. Usati canali di prova e sonde simulate per controllare riconnessione, identità errata, diritti di sola lettura e interfaccia. Verificati anche l’aggiornamento dalla 2.3.0, l’installazione del servizio, due aperture successive e una scansione da terminale durante il monitoraggio. Nessuna autorizzazione richiesta alle riaperture. Verificata la configurazione di avvio automatico senza riavviare Windows. |
| Ripristino | Verificata l’integrità dei rapporti preesistenti. Servizio lasciato attivo per il monitoraggio richiesto. Rimozione separata disponibile dalle impostazioni delle app di Windows. |

## 21 dicembre 2026 · Dial EX 2.4.1

| Fase | Intervento e verifica |
|---|---|
| Difetto | Riprodotte con dati sintetici le tracce dei numeri delle temperature nei pulsanti inattivi. Il test di ridisegno su una superficie già utilizzata falliva con la 2.4.0. |
| Correzione | I pulsanti e l’interruttore personalizzato ridisegnano il fondo opaco del contenitore per tutta la loro superficie, compresi gli angoli, prima di disegnare icone, bordi e testo. |
| Verifica | Superate 146 verifiche automatiche. Aggiunti confronti tra superfici pulite e già disegnate per menu, durate e interruttore. Provati i cambi di pagina e il passaggio dalla vista compatta a quella estesa. |
| Aggiornamento | Verificati aggiornamento MSI dalla 2.4.0, collegamento Start, integrità dei rapporti preesistenti e funzionamento dei sensori. Controllati i pulsanti con i dati in tempo reale dopo il passaggio da 30 a 120 secondi e ritorno e il cambio fra Analisi e Temperature. Ripristinata la durata iniziale. Servizio invariato. |

## 21 dicembre 2026 · Dial EX 2.4.2

| Fase | Intervento e verifica |
|---|---|
| Diagnosi | Il pulsante di gestione richiedeva una scansione della sessione corrente. Il calcolo della CPU scartava dall’elenco gestibile le istanze ancora presenti con consumo nullo. Confrontati in sola lettura gli orari di avvio restituiti dai contatori e da Windows. |
| Correzione | Mantenute le istanze attive a CPU zero. Il pulsante indica come selezionare la riga. Dai rapporti salvati parte una ricerca locale per nome esatto, con percorso attuale, ora di avvio e selezione esplicita del PID anche per un solo risultato. Il rapporto resta invariato. |
| Protezioni | Aggiunto il confronto del percorso prima della chiusura. Rimangono i controlli su PID, ora di avvio, utente, sessione e processi protetti. La protezione degli agenti resta attiva anche se il genitore rilevato nel rapporto è già uscito. |
| Classificazione | Le nuove scansioni riconoscono le altre istanze dello stesso eseguibile di Dial EX dal percorso. Verificato con dati sintetici che un omonimo in una cartella diversa resti separato. |
| Collaudo | Superate 153 verifiche nella prima compilazione e 154 nella versione finale. Provati l’apertura dal rapporto salvato, l’annullamento, l’assenza di risultati e il blocco con percorso o ora di avvio diversi. Terminata una copia temporanea di prova con CPU simulata allo 0%. Chiusa normalmente la seconda copia. |
| Installazione e ripristino | Conservati i pacchetti precedenti e verificato l’aggiornamento MSI dalla 2.4.1. Controllati collegamento Start, integrità dei rapporti e lettura dei tre gruppi di sensori. Verificati sulla versione installata il blocco della diagnostica e l’abilitazione del comando dopo la selezione di un PID, senza inviare richieste di chiusura. Ripristinati filtro e scheda iniziali. Nessun intervento su servizio o driver. |

## 30 dicembre 2026 · Sospensione durante l’inattività e accesso remoto

| Fase | Intervento e verifica |
|---|---|
| Obiettivo | Consentire la sospensione automatica tra gli incarichi di Codex e preservare la raggiungibilità del PC fino alla verifica del risveglio via Internet. |
| Diagnosi | Verificati gli stati di sospensione, il piano attivo e l’abilitazione della scheda cablata al risveglio con pacchetto magico. Controllati il servizio e il rilevamento locale di [RustDesk](https://rustdesk.com/docs/en/self-host/client-configuration/advanced-settings/#enable-lan-discovery). Per il risveglio via Internet occorre un mittente nella rete locale, ad esempio un [gateway compatibile](https://community.ui.com/releases/UniFi-Network-Application-11-1-61/d5c47b21-996c-4386-bee9-18643d92b2e7). |
| Modifica locale | Preparato un [piano separato](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options) con 30 minuti di inattività a rete. Lasciato attivo il piano originale senza sospensione automatica. Avviato un controllo per utente che considera il blocco di scrittura della sessione e lo stato dell’ultimo incarico, senza leggere i messaggi. Aggiunti avvio all’accesso e pannello locale. Nessuna modifica ai pacchetti di Dial EX. |
| Verifica | Con dati sintetici verificati turni conclusi, interrotti o simultanei, file residui e stati superati. Controllati l’avvio di una sola istanza, la richiesta di [mantenere attivo il sistema](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-setthreadexecutionstate) senza vincolare il display e il rilascio dopo l’ultimo incarico. Confrontati i valori dei piani e verificato il vincolo di conferma nel pannello. |
| Prova da eseguire in presenza | Verificare il risveglio da rete mobile e la successiva connessione RustDesk prima di scegliere il piano con timer. Nessuna sospensione di prova, apertura di porte o modifica del router. |
| Ripristino | Dal pannello locale, Torna a Mai seleziona il piano originale. Per rimuovere il controllo si possono disattivare l’avvio all’accesso ed eliminare il piano aggiunto una volta inattivo. Procedura completa conservata sul PC. |

## 30 dicembre 2026 · Dial AI EX 2.5.0

| Fase | Intervento e verifica |
|---|---|
| Obiettivo | Adottare il nome Dial AI EX per il prodotto e il progetto GitHub, conservando cronologia, rapporti e lettura automatica dei sensori. |
| Repository | Verificati il ramo principale e i tre file della release precedente. Rinominato il repository esistente prima in Dial-EX e poi in Dial-AI-EX. Aggiornati descrizione, origine Git e collegamenti. Identità e visibilità privata confermate. |
| Modifica | Aggiornati interfaccia, marchio, rapporti HTML, pacchetti MSI, versione portatile e collegamento Start. Conservati gli identificativi di aggiornamento e il protocollo del lettore automatico. Il cambio di nome mantiene l’analisi locale. |
| Dati | L’app cerca prima l’archivio del nuovo nome e poi quelli delle due versioni precedenti. Riconosce la categoria della diagnostica nei vecchi rapporti senza riscriverli. Restano protetti entrambi i nomi degli eseguibili. |
| Verifica | Superate 160 verifiche automatiche in entrambi i cicli. La prima anteprima mostrava il nuovo marchio tagliato nel menu. Adattato il carattere allo spazio disponibile e controllate le schermate con dati simulati. Verificati nome, versione e identificativi dei due installer. |
| Installazione e ripristino | Conservati i pacchetti 2.4.2 per il ripristino. Provato l’aggiornamento alla 2.5.0, l’avvio dal nuovo collegamento e il titolo della finestra. Verificata l’integrità di registro e rapporti. Il servizio preesistente è rimasto attivo, senza reinstallare servizio o driver. |

## 30 dicembre 2026 · Accesso pubblico a Dial AI EX

| Fase | Intervento e verifica |
|---|---|
| Obiettivo e controllo | Consentire la consultazione del progetto e il download senza account. Esaminati 11 commit, 183 versioni di file di testo, 38 immagini della documentazione, descrizioni delle release ed elenco dei 33 allegati. Non sono emersi rapporti personali o credenziali nei contenuti esaminati. |
| Modifica | Reso pubblico il [repository Dial AI EX](https://github.com/educationresempio-alt/Dial-AI-EX) mantenendo cronologia, tag e release. Nessuna modifica ai pacchetti o alle installazioni. |
| Verifica | Confermato l’accesso senza autenticazione al progetto e alla release 2.5.0. Scaricati MSI, EXE e file delle impronte senza autenticazione e confrontati i rispettivi SHA-256 con le copie locali. Tutti corrispondenti. |
| Ripristino | È possibile riportare il repository a visibilità privata. Le copie già scaricate restano a disposizione di chi le ha ottenute. |

## 30 dicembre 2026 · Pagina GitHub e download diretti

| Fase | Intervento e verifica |
|---|---|
| Obiettivo | Rendere immediato il download e spiegare come interpretare la prima scansione. |
| Modifica | Creati un banner e due pulsanti SVG locali per installer MSI e versione portatile EXE. I collegamenti puntano ai file dell’ultima release. Il README illustra analisi, temperature, processi e registro con dati simulati. Le istruzioni dettagliate sono raccolte nella [guida completa](GUIDA.md). |
| Verifica | Verificati la conversione Markdown su GitHub, le anteprime chiare e scure a larghezze diverse, i tre SVG, 38 riferimenti locali e le 13 sezioni della guida precedente. Scaricati senza autenticazione i due pacchetti e le impronte tramite i nuovi link. I tre SHA-256 corrispondono alle copie locali della 2.5.0. |
| Ripristino | La modifica riguarda solo documentazione e immagini. Il README precedente si recupera dalla cronologia Git. Nessun aggiornamento dell’app, dei rapporti o dei pacchetti. |

## 30 dicembre 2026 · Collegamento ai post LinkedIn

| Fase | Intervento e verifica |
|---|---|
| Obiettivo | Rendere raggiungibili dal progetto i post dell’autore senza pubblicare contenuti sui social. |
| Verifica | Confrontato il profilo indicato su GitHub con quello attivo su LinkedIn. Verificata la destinazione della scheda Post. La visibilità dei contenuti dipende da LinkedIn. |
| Modifica e ripristino | Aggiunto un collegamento diretto nel README, rimovibile eliminando il relativo paragrafo. Nessuna pubblicazione su LinkedIn, modifica del profilo o sincronizzazione automatica. |

## 31 dicembre 2026 · Descrizione del progetto su GitHub

| Fase | Intervento e verifica |
|---|---|
| Obiettivo | Spiegare come individuare i programmi che rallentano il PC mentre lavorano gli agenti AI. |
| Modifica | Aggiornati la descrizione breve e il README per evidenziare il confronto dei consumi di CPU e RAM di ChatGPT, Codex, processi avviati e altre applicazioni. |
| Verifica e ripristino | Controllati i riferimenti alle metriche nella guida. Le modifiche riguardano solo la presentazione del progetto. Il testo precedente del README resta nella cronologia Git. |

## Licenza e presentazione di Dial AI EX

| Fase | Intervento e verifica |
|---|---|
| Obiettivo | Consentire l’uso gratuito anche in azienda e riservare ai titolari l’autorizzazione alla rivendita anche di versioni modificate. |
| Modifica | Aggiunta la licenza personalizzata in LICENSE. Il README descrive il monitoraggio degli agenti, le temperature e le condizioni per modifiche personali e contributi. |
| Verifica | Verificati l’assenza di una precedente licenza generale, il riferimento alle licenze dei componenti di terzi nella guida e il collegamento dal README. |
| Ripristino | La cronologia Git conserva la presentazione precedente. Un eventuale cambio di licenza richiede una valutazione separata dei diritti già concessi. |

## GPU nella presentazione su GitHub

| Intervento | Dettaglio |
| --- | --- |
| Obiettivo | Rendere visibile il monitoraggio GPU nella descrizione del progetto. |
| Modifica | Aggiornati la descrizione breve e il README con le indicazioni per trovare il carico della GPU nel rapporto HTML. |
| Verifica | WindowsProbe e Html confermano la lettura del motore più attivo a fine scansione. Il grafico in tempo reale mostra la temperatura. Verificata la descrizione salvata su GitHub. |
| Ripristino | Ripristinare la descrizione precedente e annullare la modifica alla documentazione. Nessuna modifica al programma. |
