# Registro tecnico di Scopri Rallentamento EX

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

Per una nuova versione annotare ogni operazione, l'esito, gli eventuali errori, la correzione e la verifica finale. Riportare nel registro locale le misure e le operazioni specifiche del computer.
