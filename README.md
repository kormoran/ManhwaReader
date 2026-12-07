# ManhwaReader

Lettore desktop per webtoon/manhwa: finestra divisa in due, file manager a sinistra e
strisce verticali a destra, con zoom che adatta ogni tavola alla larghezza del pannello.

**Versione 1.0.0** · [Download](https://github.com/kormoran/ManhwaReader/releases/latest) ·
[Changelog](CHANGELOG.md) · Licenza MIT

![Lettura](docs/screenshot-lettura.png)

![Libreria](docs/screenshot-libreria.png)

## Download

Dalla pagina [Releases](https://github.com/kormoran/ManhwaReader/releases):

| Pacchetto | Dimensione | Prerequisito |
| --- | --- | --- |
| `ManhwaReader-1.0.0-standalone.msi` | ~55 MB | nessuno (runtime .NET 10 incluso) |
| `ManhwaReader-1.0.0.msi` | ~4 MB | .NET 10 Desktop Runtime (x64) |

Entrambi installano in `C:\Program Files\ManhwaReader`, creano le scorciatoie nel menu Start e
sul desktop e si disinstallano da "App e funzionalità".

## Requisiti

- Windows 10/11 a 64 bit
- .NET 10 SDK per compilare, .NET Desktop Runtime 10 per eseguire la build framework-dependent

## Avvio

```powershell
.\build.ps1
src\ManhwaReader.App\bin\Debug\net10.0-windows\ManhwaReader.exe
```

`build.ps1` compila il progetto App (la solution `ManhwaReader.sln` contiene solo quello; il
Core arriva per riferimento) e stampa il percorso dell'eseguibile. Opzioni: `-Run` (compila e
avvia), `-Release`, `-Tools` (compila anche SampleGen e SmokeTest).

`dotnet build .\ManhwaReader.sln` funziona anch'esso: la solution ha un solo progetto perché in
questa shell i build di soluzione multi-progetto falliscono con "0 errori" e codice 1 (MSBuild
non riesce a far comunicare i nodi paralleli); per gli strumenti si usa `build.ps1 -Tools`, che
compila ogni progetto separatamente con `-m:1 -nr:false`.

L'eseguibile accetta un percorso: `ManhwaReader.exe "D:\Fumetti\Serie\Capitolo 01"` oppure
`ManhwaReader.exe "D:\Fumetti\Capitolo 01.zip"`.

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

ZIP vengono letti direttamente; TAR e RAR vengono estratti una volta in
`%LOCALAPPDATA%\ManhwaReader\cache\archives` (la cache si può spostare con la variabile
d'ambiente `MANHWA_CACHE`). L'estrazione di TAR/RAR usa `7z.exe` (preferito) oppure `tar.exe`
di Windows come ripiego: senza 7-Zip installato i RAR non si aprono.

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

## Strumenti di sviluppo

```powershell
# libreria di prova (due capitoli, uno ZIP, un TAR, una striscia da 9000 px)
dotnet run --project tools/SampleGen -- samples

# verifica logica di base
dotnet run --project tools/SmokeTest -- samples

# analisi di un archivio o cartella reale (pagine, dimensioni, tempi di decodifica)
dotnet run --project tools/SmokeTest -- --inspect "D:\p3p\qualche archivio.zip"

# disegna l'interfaccia in un PNG (diagnostica, senza mostrare finestre)
dotnet run --project src/ManhwaReader.App -- --render shots/ui.png "samples\Serie Demo\Capitolo 01" --split 380 --scroll 3000
dotnet run --project src/ManhwaReader.App -- --render-prefs shots/preferenze.png

# prova di scorrimento con verifica della cache (avanti/indietro, poi salva un PNG in %TEMP%)
dotnet run --project src/ManhwaReader.App -- --stress "D:\p3p\qualche archivio.zip"
```

Per compilare anche gli strumenti in una shell confinata (sandbox DSH) usare
`.\build.ps1 -Tools`: i build multi-progetto di MSBuild possono fallire senza messaggi.

## Installazione (MSI)

Ci sono due pacchetti, con lo stesso prodotto e lo stesso `UpgradeCode` (si possono installare
uno sopra l'altro):

| Pacchetto | Dimensione | Prerequisito |
| --- | --- | --- |
| `ManhwaReader-1.0.0.msi` | ~4 MB | .NET 10 Desktop Runtime (x64) |
| `ManhwaReader-1.0.0-standalone.msi` | ~55 MB | nessuno (runtime incluso) |

```powershell
.\installer\build-all.ps1          # crea tutti e due
.\installer\build-msi.ps1          # solo il leggero
.\installer\build-msi.ps1 -SelfContained   # solo l'autonomo
```

Entrambi:

- installano in `C:\Program Files\ManhwaReader` (perMachine, serve l'elevazione);
- creano la scorciatoia nel menu Start e sul desktop;
- si disinstallano da "App e funzionalità";
- usano `UpgradeCode` fisso: le versioni successive si installano sopra la precedente
  (`MajorUpgrade`, con blocco dei downgrade).

Se manca .NET, l'app framework-dependent lo segnala all'avvio con il link per scaricarlo;
l'autonomo non richiede nulla.

Per una nuova versione aggiornare `Version` in `installer\ManhwaReader.wxs` e il parametro
`-Version` degli script.

WiX Toolset v7 richiede l'accettazione della EULA OSMF: gli script passano `-acceptEula wix7`
per la singola build; per renderla permanente: `wix eula accept wix7`.

### Installer autonomo (runtime incluso)

Un MSI che non richieda .NET sul PC di destinazione si costruisce con `-SelfContained`: il
runtime viene copiato dentro il pacchetto (il MSI passa da ~4 MB a ~55 MB). Servono i tre
runtime pack di .NET 10 x64, da scaricare **col browser** su una macchina con rete e copiare
in una cartella (es. `C:\packs`):

| Pacchetto | URL |
| --- | --- |
| `Microsoft.NETCore.App.Runtime.win-x64` 10.0.13 | `https://api.nuget.org/v3-flatcontainer/microsoft.netcore.app.runtime.win-x64/10.0.13/microsoft.netcore.app.runtime.win-x64.10.0.13.nupkg` |
| `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13 | `https://api.nuget.org/v3-flatcontainer/microsoft.windowsdesktop.app.runtime.win-x64/10.0.13/microsoft.windowsdesktop.app.runtime.win-x64.10.0.13.nupkg` |
| `Microsoft.AspNetCore.App.Runtime.win-x64` 10.0.13 | `https://api.nuget.org/v3-flatcontainer/microsoft.aspnetcore.app.runtime.win-x64/10.0.13/microsoft.aspnetcore.app.runtime.win-x64.10.0.13.nupkg` |

Poi:

```powershell
.\installer\build-msi.ps1 -SelfContained -PacksFolder C:\packs
```

`-PacksFolder` crea un NuGet.config temporaneo con la sola cartella dei pack, così il restore
non prova a contattare nuget.org (che in questa macchina non risponde). Se invece il PC ha
rete da una shell normale, basta senza opzioni:

```powershell
dotnet publish src\ManhwaReader.App -c Release -r win-x64 --self-contained true
```

e NuGet scarica i pack da solo nel cache utente.

La versione dei pack deve stare nella stessa banda del runtime (10.0.x): con 10.0.13 si
incorpora quel runtime.

## Pubblicazione

Gli installer si producono con `.\installer\build-all.ps1` (vedi "Installazione (MSI)"). Per una
build self-contained senza installer:

```powershell
dotnet publish src\ManhwaReader.App -c Release -r win-x64 --self-contained true
```

Richiede la prima volta i runtime pack di .NET 10 (vedi "Installer autonomo").

## Limiti noti / prossimi passi

- Nessuna barra di scorrimento visibile: lo scorrimento è affidato a tastiera e rotella.
- La posizione di lettura non viene memorizzata fra una sessione e l'altra.
- I RAR dipendono da 7-Zip finché non si aggiunge SharpCompress (MIT, sola lettura, incluso nell'exe).
- Mancano test unitari veri: per ora c'è `tools/SmokeTest`.

## Licenza

MIT — vedi [LICENSE](LICENSE).