<h1 align="center">
  <img src="docs/dial-ai-ex.svg" width="1120" alt="Dial AI EX · Diagnostica per Windows">
</h1>

<p align="center">
  <strong>Quali programmi rallentano il PC e sottraggono risorse agli agenti AI?</strong><br>
  Dial AI EX riunisce in un unico programma gratuito funzioni di Gestione attività di Windows, CPU Temp e altri strumenti di monitoraggio.<br>
  <strong>Monitora CPU, GPU, RAM e disco.</strong> Segui in tempo reale le temperature di GPU, processore e scheda madre sui dispositivi supportati.<br>
  Confronta l’uso di CPU e RAM di ChatGPT, Codex e dei processi che avviano con quello delle altre app.
</p>

<p align="center">
  <a href="LICENSE"><strong>Licenza e codice sorgente pubblico</strong></a><br>
  Uso gratuito anche in azienda. Puoi modificare il codice per uso personale e contribuire al progetto.<br>
  La rivendita, anche di versioni modificate, e l’integrazione in prodotti commerciali richiedono un’autorizzazione scritta.
</p>

<p align="center">
  <a href="https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/Dial-AI-EX.msi"><img src="docs/scarica-windows.svg" alt="Scarica Dial AI EX per Windows · Installer MSI a 64 bit" width="286"></a>
  &nbsp;
  <a href="https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/Dial-AI-EX.exe"><img src="docs/portatile.svg" alt="Scarica la versione portatile EXE senza installazione" width="254"></a>
</p>

<p align="center">
  Windows 10 e 11 a 64 bit · .NET Framework 4.8 o successivo<br>
  <a href="https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest">Ultima versione</a> · <a href="https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/SHA256SUMS.txt">SHA-256</a> · <a href="docs/GUIDA.md">Guida completa</a>
</p>

<p align="center">
  <a href="https://www.linkedin.com/in/exampleraff/recent-activity/all/"><strong>Leggi i miei post su LinkedIn ↗</strong></a>
</p>

## Una prova di 30 secondi

1. **Apri Dial AI EX.** L’[installer MSI](https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/Dial-AI-EX.msi) aggiunge l’app al menu Start. Se preferisci avviarla subito, usa l’[eseguibile portatile](https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/Dial-AI-EX.exe).
2. **Riproduci il rallentamento.** In **Analisi** scegli **30 s**, premi **Avvia scansione** e continua a lavorare.
3. **Trova il programma più attivo.** Ordina la tabella per **CPU**, **RAM max** o **I/O**. Apri **Dettagli** per controllare il programma selezionato.
4. **Controlla il carico della GPU.** Apri **Rapporto HTML** e cerca **Grafica**. Se Windows fornisce i dati, trovi la percentuale di utilizzo del motore GPU più attivo al termine della scansione. È una lettura istantanea.

![Analisi di esempio con CPU al 94,9%, grafico della scansione e processi ordinati per utilizzo della CPU](docs/anteprima.png)

In questo esempio con dati simulati, la CPU media è al **94,9%**. I processi esterni agli agenti usano il **17,5%**. La prima riga mostra due istanze di Blender avviate dagli agenti che insieme usano il **67,4%** della CPU. Per verificare quanto incide il lavoro simultaneo, ripeti la misura con un solo rendering alla volta.

Il filtro **Fuori dagli agenti** permette di esaminare gli altri programmi. La voce **CPU senza agenti** esclude ChatGPT, Codex, i processi che Dial AI EX riconosce come loro discendenti e la diagnostica stessa. La misura avviene senza interrompere i lavori.

## Temperature in tempo reale

All’apertura, **Temperature** mostra i sensori disponibili di processore, scheda madre e GPU. Il grafico si aggiorna circa ogni due secondi. Passa il puntatore su un picco per vedere l’ora e confrontare le tre letture nello stesso istante.

![Grafico delle temperature con le tre letture allo stesso istante e tabella dei valori attuali, minimi, medi e massimi](docs/temperature.png)

Se vedi **n.d.**, apri **Configura sensori**. Alcune sonde richiedono il driver facoltativo PawnIO. Puoi autorizzare il lettore per una sessione o installare il servizio per le aperture successive. La disponibilità dipende dall’hardware e dal firmware. [Configura i sensori passo per passo](docs/GUIDA.md#lettura-automatica-di-cpu-e-scheda-madre).

## Prima di chiudere un processo

La categoria **Da verificare** invita a controllare firma, editore e posizione del file. Anche un programma legittimo può essere privo di firma. In **Dettagli** puoi mostrare il file, confrontare la sua impronta o richiedere un controllo antivirus.

<p align="center">
  <img src="docs/verifica.png" width="620" alt="Dettagli di UtilityDemo, un programma di esempio senza firma digitale">
</p>

**Termina processo…** apre l’elenco delle istanze attive. Controlla percorso, PID e ora di avvio, soprattutto se stai consultando un rapporto salvato. Salva il lavoro e preferisci **Chiedi chiusura** quando è disponibile. La terminazione forzata richiede conferma e può causare la perdita di dati.

[Capire le categorie](docs/GUIDA.md#come-controllare-un-processo) · [Gestire una singola istanza](docs/GUIDA.md#come-chiudere-un-processo)

## Verifica se il PC è migliorato

Annota nel **Registro** la modifica che hai fatto e ripeti la scansione con la stessa durata. In **Cronologia** puoi riaprire i risultati e confrontarli con la prova precedente. Il **Rapporto HTML** si consulta anche offline.

<details>
<summary>Guarda un esempio di registro</summary>

![Registro di esempio con la riduzione delle attività simultanee e il controllo delle temperature](docs/registro.png)

</details>

Le schermate usano dati simulati. Sul tuo PC, rapporti e note rimangono nella **Cartella dati**. Prima di condividerli, controlla i nomi dei programmi e le informazioni sull’hardware. [Dati salvati e riservatezza](docs/GUIDA.md#registro-e-riservatezza).

## Domande frequenti

<details>
<summary>Quale file devo scaricare per aggiornare Dial EX?</summary>

Chiudi la versione precedente e avvia [Dial-AI-EX.msi](https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/Dial-AI-EX.msi). L’app riutilizza l’archivio esistente. Se hai già configurato il servizio **Dial EX - Sensori**, puoi continuare a usarlo.

</details>

<details>
<summary>Come posso verificare il download?</summary>

I pacchetti di Dial AI EX sono privi di firma digitale. Scarica [SHA256SUMS.txt](https://github.com/educationresempio-alt/Dial-AI-EX/releases/latest/download/SHA256SUMS.txt) dalla stessa release. In PowerShell, nella cartella del download, esegui il comando relativo al file che hai scelto e confronta il risultato con l’impronta pubblicata.

```powershell
Get-FileHash .\Dial-AI-EX.msi -Algorithm SHA256
Get-FileHash .\Dial-AI-EX.exe -Algorithm SHA256
```

</details>

<details>
<summary>Serve un account o un servizio di intelligenza artificiale?</summary>

La diagnostica viene eseguita sul PC e non richiede un account. Se richiedi il controllo antivirus di un file, il provider configurato in Windows può usare i propri servizi cloud.

</details>

---

[Guida completa](docs/GUIDA.md) · [Uso da PowerShell](docs/GUIDA.md#uso-da-powershell) · [Compilazione e test](docs/GUIDA.md#compilazione-e-test) · [Registro tecnico](docs/INTERVENTI.md) · [Tutte le versioni](https://github.com/educationresempio-alt/Dial-AI-EX/releases)
