# Changelog

Tutte le modifiche rilevanti di ManhwaReader. Formato basato su
[Keep a Changelog](https://keepachangelog.com/it/1.1.0/), versioni con
[Semantic Versioning](https://semver.org/lang/it/).

## [1.0.2] - 2026-12-08

### Aggiunto

- Dialog **Informazioni** (`F1` o pulsante "i" nella barra del pannello sinistro): versione del
  programma, crediti dell'applicazione e dell'icona (Icon art by Magnific,
  https://www.flaticon.com/authors/magnific) con link cliccabile.
## [1.0.1] - 2026-12-07

### Aggiunto

- Lettura **nativa degli archivi RAR** tramite SharpCompress (MIT): i RAR normali si aprono
  senza estrarli e senza 7-Zip (un archivio da 44 MB si apre in ~120 ms). 7-Zip resta solo
  come ripiego per i casi non gestiti.
- Predisposto il supporto ai **RAR multi-volume** (`nome.partN.rar`, oppure `nome.rar` +
  `nome.r00`, `nome.r01`…): da verificare su un archivio reale.
- I RAR **solidi** vengono estratti in cache con SharpCompress, in lettura sequenziale.
- **Icona del programma**: nell'eseguibile, nella finestra e nei dialoghi, e come icona in
  "App e funzionalità" per l'installer.

### Corretto

- La **cartella iniziale** salvata nelle preferenze non veniva usata all''avvio: il file manager
  si ricaricava sulla cartella utente subito dopo la navigazione iniziale.
- Il **selettore cartelle** restituiva la cartella in cui si trovava invece di quella
  evidenziata; ora vince la selezione (o, se non c''è, la cartella corrente) e il pulsante si
  chiama "Seleziona".

### Cambiato

- Gli installer includono `SharpCompress.dll`: il pacchetto leggero passa da ~4 a ~5 MB,
  l'autonomo da ~55 a ~56 MB.

### Non supportato

- Archivi RAR cifrati (servirebbe la password).
## [1.0.0] - 2026-12-07

Prima versione rilasciata.

### Aggiunto

- Lettore webtoon a **scorrimento continuo**: frecce, rotella, `PgSu`/`PgGiù`, `Home`/`End`,
  con interpolazione morbida e nessuno scatto ai confini fra tavole.
- **Zoom adatta-larghezza per ogni tavola**, ricalcolato in continuo mentre si trascina la
  divisione fra i due pannelli, con la posizione di lettura ancorata.
- **File manager** a sinistra: cartelle, unità e archivi, ordinamento naturale dei nomi,
  `Invio`/doppio clic per aprire, `Backspace` per risalire.
- Formati: cartelle con `.webp`/`.jpg`/`.jpeg`/`.png`; archivi `.zip`, `.cbz`, `.tar`,
  `.tgz`, `.rar`, `.cbr` (ZIP letti direttamente, TAR/RAR estratti in cache).
- **Salto pagina** dalla barra di stato: numero di tavola + `Invio`; l'indicatore "Tavola X / Y"
  si aggiorna solo quando la tavola è davvero disegnata.
- **Preferenze** (`Ctrl+,` o `⚙`): passi di scorrimento, morbidezza, cache immagini, spazio fra
  le tavole (0–40 px, default 2), sfondo del lettore, lingua, cartella iniziale. La larghezza
  del pannello viene ricordata.
- **Undici lingue** (italiano, inglese, cinese, hindi, spagnolo, francese, arabo, bengalese,
  russo, portoghese, urdu) con layout da destra a sinistra per arabo e urdu.
- **Installer MSI** in due varianti: leggero (~4 MB, richiede .NET 10 Desktop Runtime) e
  autonomo (~55 MB, runtime incluso). Scorciatoie Start Menu e desktop, disinstallazione
  standard, aggiornamento in-place tramite `UpgradeCode` fisso.
- Strumenti di sviluppo: `tools/SampleGen` (libreria di prova), `tools/SmokeTest`
  (verifiche senza interfaccia, con `--inspect` per analizzare un archivio reale),
  modalità diagnostiche `--render`, `--render-prefs`, `--render-picker`, `--stress`,
  `--check-strings`.

### Corretto

- Le tavole JPEG larghe 1440 px restavano "non disponibili": la riduzione richiesta a `SKCodec`
  non è supportata per i JPEG e restituiva `null`. Ora si decodifica alla dimensione nativa e
  si ridimensiona ogni striscia con filtro Mitchell.
- Dopo alcune tavole compariva una sola **striscia orizzontale** per tavola: la cache evinceva
  singole strisce, la tavola veniva ridecodificata e le strisce già presenti venivano reinserite
  nel conteggio della memoria. La cache ora è a granularità di tavola.
- Le impostazioni venivano perse in silenzio quando `%LOCALAPPDATA%` non era scrivibile: ora si
  ripiega su `%APPDATA%` e poi accanto all'eseguibile, con avviso visibile in caso di errore.
- Crash (`0xc0000409` in `ucrtbase.dll`) aprendo il selettore cartelle di Windows: sostituito con
  un selettore WPF interno.
- `dotnet build ManhwaReader.sln` poteva fallire senza messaggi con la solution multi-progetto;
  la solution contiene ora il solo progetto App e `build.ps1` compila anche gli strumenti.

### Limitazioni note

- Nessuna barra di scorrimento visibile: lo scorrimento è affidato a tastiera e rotella.
- La posizione di lettura non viene memorizzata fra una sessione e l'altra.
- Gli archivi RAR richiedono 7-Zip installato (o `tar.exe` come ripiego).
- I test sono un harness (`tools/SmokeTest`), non una suite unitaria.

[1.0.2]: https://github.com/kormoran/ManhwaReader/releases/tag/v1.0.2
[1.0.1]: https://github.com/kormoran/ManhwaReader/releases/tag/v1.0.1
[1.0.0]: https://github.com/kormoran/ManhwaReader/releases/tag/v1.0.0
