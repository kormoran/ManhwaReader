# ManhwaReader

Lettore desktop per webtoon/manhwa: finestra divisa in due, file manager a sinistra e
strisce verticali a destra, con zoom che adatta ogni tavola alla larghezza del pannello.

[![CI](https://github.com/kormoran/ManhwaReader/actions/workflows/ci.yml/badge.svg)](https://github.com/kormoran/ManhwaReader/actions/workflows/ci.yml)

**Versione 1.0.2** · [Download](https://github.com/kormoran/ManhwaReader/releases/latest) ·
[Changelog](CHANGELOG.md) · Licenza MIT

![Lettura](docs/screenshot-lettura.png)

![Libreria](docs/screenshot-libreria.png)

## Download

Dalla pagina [Releases](https://github.com/kormoran/ManhwaReader/releases):

| Pacchetto | Dimensione | Prerequisito |
| --- | --- | --- |
| `ManhwaReader-1.0.2-standalone.msi` | ~56 MB | nessuno (runtime .NET 10 incluso) |
| `ManhwaReader-1.0.2.msi` | ~5 MB | .NET 10 Desktop Runtime (x64) |

Entrambi installano in `C:\Program Files\ManhwaReader`, creano le scorciatoie nel menu Start e
sul desktop e si disinstallano da "App e funzionalità".

## Requisiti

- Windows 10/11 a 64 bit
- .NET 10 SDK per compilare, .NET Desktop Runtime 10 per eseguire la build framework-dependent

## Comandi

| Comando | Azione |
| --- | --- |
| `↑` / `↓` | scorre di 90 px (con accelerazione morbida se tenuto premuto) |
| `PgSu` / `PgGiù` | scorre di circa una schermata |
| Rotella del mouse | scorre di 110 px per tacca |
| `Home` / `End` | inizio / fine capitolo |
| `Tab` o clic | sposta il focus fra i due pannelli (il bordo blu indica quello attivo) |
| `↑` / `↓` sul pannello sinistro | muove la selezione |
| `Invio` o doppio clic | entra nella cartella / apre l'archivio |
| `Backspace` o freccia `↑` in alto | cartella superiore |
| `Ctrl+,` o il pulsante `⚙` | apre le preferenze |
| Numero nella casella in basso + `Invio` | salta a quella tavola |
| `F1` | informazioni su ManhwaReader e crediti |
| `F11` | fullscreen senza bordi |
| `Esc` | esce dal fullscreen (la finestra resta massimizzata) |

La finestra si apre massimizzata; il fullscreen è solo su richiesta. Nella barra di stato a
sinistra compare "Tavola X / Y", aggiornato solo quando la tavola è davvero disegnata, con
accanto una casella dove scrivere il numero di tavola e premere `Invio` per saltarci (la
casella si riallinea da sola alla tavola corrente quando scorri).

## Preferenze

![Preferenze](docs/screenshot-preferenze.png)

Si aprono con `Ctrl+,` o dal pulsante `⚙` in alto a sinistra e vengono salvate in
`%LOCALAPPDATA%\ManhwaReader\settings.json` (se quella cartella non è scrivibile, accanto
all'eseguibile in `ManhwaReader.settings.json`; il percorso effettivo è indicato in fondo al
dialog). Chiudere con la X applica le modifiche, `Annulla` le scarta.

- passo delle frecce, della rotella e di `PgSu`/`PgGiù`;
- morbidezza dello scorrimento (costante di smorzamento);
- cache immagini in MB (si applica al capitolo successivo);
- spazio fra le tavole in pixel (0 = tavole unite, come prima);
- sfondo del lettore: nero, scuro, grigio, bianco, seppia;
- **lingua dell'interfaccia** (undici lingue, si applica subito dopo Salva);
- cartella iniziale all'avvio.

La larghezza del pannello sinistro viene salvata automaticamente quando trascini la divisione
o chiudi l'app.

## Lingue

L'interfaccia è tradotta in undici lingue (le dieci più parlate al mondo più l'italiano):

| Codice | Lingua | Note |
| --- | --- | --- |
| `it` | Italiano | predefinita |
| `en` | English | ripiego per le traduzioni mancanti |
| `zh` | 中文 | |
| `hi` | हिन्दी | |
| `es` | Español | |
| `fr` | Français | |
| `ar` | العربية | layout da destra a sinistra |
| `bn` | বাংলা | |
| `ru` | Русский | |
| `pt` | Português | |
| `ur` | اردو | layout da destra a sinistra |

La lingua si sceglie in Preferenze → Lingua, viene salvata in `settings.json`
(`"Language": "en"`) e si applica subito, senza riavviare. Per arabo e urdu anche l'intera
finestra passa a `FlowDirection.RightToLeft` (pannelli e barre specchiati).

Tutte le frasi stanno in un solo file, [Strings.cs](src/ManhwaReader.App/Localization/Strings.cs):
ogni riga contiene la stessa frase in tutte le lingue, nell'ordine di `Strings.Languages`.
Per aggiungere una lingua si aggiunge una voce in `Languages` e un valore per ogni riga; per
controllare che non manchino traduzioni:

```powershell
dotnet run --project src/ManhwaReader.App -- --check-strings report.txt
```

## Formati

- cartella con immagini `.webp`, `.jpg`, `.jpeg`, `.png` (un capitolo per cartella)
- archivi `.zip`, `.cbz`, `.tar`, `.tgz`, `.rar`, `.cbr`

ZIP e RAR normali vengono letti **direttamente**, senza estrarli: gli RAR passano da
SharpCompress (incluso nell'app), quindi **7-Zip non serve più** per i RAR. Restano letti in
cache (cartella `%LOCALAPPDATA%\ManhwaReader\cache\archives`, spostabile con `MANHWA_CACHE`):
i RAR **solidi**, i TAR (`tar.exe`) e i casi che SharpCompress non gestisce, dove si ripiega
su `7z.exe` e poi su `tar.exe`.

Ordinamento naturale dei nomi (`tavola 2` prima di `tavola 10`), esclusione di file non
immagine e di cartelle di servizio (`__MACOSX`, `Thumbs.db`, `ComicInfo.xml`).

## Comportamento della lettura

- Ogni tavola è scalata in modo da riempire la larghezza del pannello destro: se trascini la
  divisione, lo zoom viene ricalcolato subito e la posizione di lettura resta ancorata.
- Le tavole sono disegnate una sotto l'altra: di default con **2 px di spazio** fra una tavola
  e la successiva, per far vedere dove finisce una e comincia l'altra (regolabile da 0 a 40 px
  nelle preferenze; 0 = tavole unite come prima). Lo scorrimento resta continuo: lo spazio è
  solo una riga di sfondo, non uno scatto.
- Le tavole sono decodificate fuori dal thread dell'interfaccia e **spezzate in strisce da
  1024 px** (cache LRU in MB configurabile): una tavola da 1440×10000 px occupa ~45 MB se
  tenuta intera, e un gruppo di immagini così grandi supera i limiti di texture del renderer
  facendo sparire le tavole successive. Disegnando a strisce la memoria resta bassa e il
  disegno non si interrompe.
- La cache è a **granularità di tavola**: una tavola è presente con tutte le sue strisce
  oppure non c'è. Con l'eviction a singole strisce una tavola poteva restare a metà, venire
  ridecodificata e reinserire le strisce già in cache, gonfiando il conteggio della memoria
  fino a lasciare una sola striscia per tavola (il difetto delle "strisce orizzontali").
- La decodifica avviene **sempre alla dimensione nativa** e il ridimensionamento lo facciamo
  noi, striscia per striscia (Mitchell). Chiedere a `SKCodec` di ridurre direttamente un JPEG
  a una larghezza arbitraria restituisce `null`: è il motivo per cui le tavole JPEG larghe
  1440 px risultavano "non disponibili" mentre i WebP funzionavano.

## Struttura

```
src/ManhwaReader.Core   capitoli, formati, estrazione, decodifica, layout, ordinamento (nessuna dipendenza WPF)
src/ManhwaReader.App    interfaccia WPF: finestra, splitter, file manager, pannello webtoon, preferenze
tools/SampleGen         genera una libreria di prova in samples/
tools/SmokeTest         verifica senza interfaccia: cartelle, ZIP, TAR, WebP, layout; con --inspect analizza un file
```

## Installazione (MSI)

- Si installa in `C:\Program Files\ManhwaReader` (per tutti gli utenti, serve l'elevazione);
- crea la shortcut nel menu Start e sul desktop;
- si disinstalla da "App e funzionalità";
- usa `UpgradeCode` fisso: le versioni successive si installeranno sopra la precedente
  (`MajorUpgrade`, con blocco dei downgrade).

Se manca .NET, l'app framework-dependent lo segnala all'avvio con il link per scaricarlo.
Per una nuova versione aggiornare `Version` in `installer\ManhwaReader.wxs` e il parametro
`-Version` degli script.
WiX Toolset v7 richiede l'accettazione della EULA OSMF: gli script passano `-acceptEula wix7`
per la singola build; per renderla permanente: `wix eula accept wix7`.

## Limiti noti / prossimi passi

- Nessuna barra di scorrimento visibile: lo scorrimento è affidato a tastiera e rotella.
- La posizione di lettura non viene memorizzata fra una sessione e l'altra.
- Gli archivi RAR **multi-volume** sono gestiti nel codice ma non ancora verificati su un archivio reale; gli RAR cifrati non sono supportati.
- Mancano test unitari veri: per ora c'è `tools/SmokeTest`.

## Licenza

MIT — vedi [LICENSE](LICENSE).