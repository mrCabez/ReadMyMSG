# ReadMyMSG

**Lettore libero e gratuito per i messaggi di posta salvati come file `.msg` (Microsoft Outlook) ed `.eml`,
per Windows, Linux e macOS.**

[Read in English](README.md)

🌐 Lingue dell'interfaccia: English · Deutsch · Español · Français · Italiano · 日本語 · 中文（简体） — [chiedi un'altra lingua](#traduzioni)

ReadMyMSG apre un singolo messaggio oppure **un'intera cartella di messaggi, sottocartelle comprese**, e
permette di **cercare in tutti contemporaneamente**. Funziona **offline, senza installazione e senza inviare
nulla su Internet**.

![ReadMyMSG mostra una cartella di messaggi: l'elenco a sinistra, il messaggio scelto con i suoi allegati a destra](docs/screenshots/main-it.png)

![Cercando «pdf» compaiono i tre messaggi con un allegato PDF](docs/screenshots/search-it.png)

<sub>I messaggi delle schermate sono esempi inventati: si trovano in [docs/screenshots/demo](docs/screenshots/demo).</sub>

## Funzioni

- Apre file `.msg` ed `.eml` uno alla volta, più insieme o un'intera cartella (a scelta con le sottocartelle).
  Funziona anche il trascinamento.
- Elenco dei messaggi ordinato per data, con **ricerca in tutti i messaggi**: oggetto, mittente, destinatari,
  testo e nomi degli allegati. La ricerca ignora maiuscole e accenti.
- Messaggi in HTML, RTF e testo semplice, con le immagini incluse nel messaggio.
- Dettagli di appuntamenti, attività e contatti salvati da Outlook.
- Allegati: apertura, salvataggio singolo o di tutti insieme. I messaggi allegati si aprono in una nuova finestra.
- **Stampa** ed **esportazione in PDF** senza limiti e senza filigrana.
- Intestazioni Internet del messaggio.
- Voce facoltativa nel menu "Apri con" dei file `.msg` ed `.eml` (Windows e Linux).
- Interfaccia in **inglese, italiano, tedesco, spagnolo, francese, giapponese e cinese semplificato**, con il menu della lingua (🌐) nella
  barra in alto. Chiunque può aggiungere altre lingue: vedi [Traduzioni](#traduzioni).

## Privacy e sicurezza

Le email contengono dati personali. ReadMyMSG è pensato per mantenerli privati:

- **Tutto avviene sul tuo computer.** Il programma non invia mai in rete messaggi, statistiche o altri dati.
  Niente telemetria e niente controllo degli aggiornamenti.
- **Le immagini esterne sono bloccate** finché non fai clic su "Mostra immagini": scaricarle potrebbe
  segnalare al mittente che hai letto il messaggio.
- **Gli script contenuti nei messaggi vengono rimossi e bloccati** e una regola di sicurezza rigorosa
  impedisce al messaggio di collegarsi a Internet.
- **I collegamenti si aprono solo dopo una conferma**, che mostra l'indirizzo del sito.
- **Gli allegati che possono contenere programmi o codice dannoso** (`.exe`, `.js`, `.sh`, `.command`,
  `.html`, `.svg`, `.csv`, …) non vengono mai aperti direttamente; si possono comunque salvare.
- Le copie temporanee degli allegati aperti vengono cancellate alla chiusura del programma.
- I messaggi vengono mostrati con il componente web del sistema operativo (WebView2 su Windows, WebKit su
  macOS e Linux). Su Windows WebView2 è un componente Microsoft che può collegarsi da solo ai servizi
  Microsoft, come fa in ogni programma che lo usa; ReadMyMSG non gli chiede mai di inviare i tuoi messaggi.
- Il programma conserva solo `settings.json`, con la lingua scelta, e su Windows la cartella di lavoro del
  motore web, usato in modalità privata. Nessun elenco dei file aperti viene conservato.

Hai trovato un problema di sicurezza? Segnalalo in privato come spiegato in [SECURITY.md](SECURITY.md) (in inglese).

## Installazione

Il programma è un pacchetto unico e completo: non serve installare .NET.

### Windows 10 e 11

1. Scarica `ReadMyMSG-win-x64.zip` dalla pagina [Releases](../../releases) ed estrailo.
2. Avvia `ReadMyMSG.exe`. Non serve installarlo; puoi tenerlo anche su una chiavetta USB.
3. La prima volta Windows può mostrare «Windows ha protetto il PC», perché il programma non ha una firma
   digitale a pagamento. Fai clic su **Ulteriori informazioni**, poi su **Esegui comunque**. Per lo stesso file
   Windows non lo chiede più.

I messaggi sono mostrati con Microsoft Edge WebView2, già presente in Windows 11 e in Windows 10
aggiornato. Se manca, installa il [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/),
gratuito.

### Linux (x64)

1. Installa WebKitGTK, usato per mostrare i messaggi:
   - Ubuntu, Debian, Linux Mint: `sudo apt install libwebkit2gtk-4.1-0`
   - Fedora: `sudo dnf install webkit2gtk4.1`
   - Arch Linux: `sudo pacman -S webkit2gtk-4.1`
   - Per l'interfaccia in giapponese o in cinese servono anche i caratteri di queste lingue, già presenti nella maggior parte dei sistemi
     (Ubuntu e Debian: `fonts-noto-cjk`; Fedora: `google-noto-sans-cjk-fonts`; Arch Linux: `noto-fonts-cjk`).
2. Scarica `ReadMyMSG-linux-x64.tar.gz` dalla pagina [Releases](../../releases) ed estrailo.
3. Avvia `ReadMyMSG` dalla cartella estratta.

### macOS

La versione per macOS è una **beta**: viene compilata e verificata automaticamente, ma non è ancora stata
provata su un Mac vero. Se trovi un problema, [segnalalo](../../issues). Serve macOS 14 (Sonoma) o successivo.

1. Scarica dalla pagina [Releases](../../releases) `ReadMyMSG-macos-arm64.zip` (Mac con processore Apple,
   M1 o successivo) oppure `ReadMyMSG-macos-x64.zip` (Mac con processore Intel), e aprilo.
2. Sposta `ReadMyMSG.app` nella cartella Applicazioni.
3. Il programma non è firmato da Apple, quindi la prima volta macOS rifiuta di aprirlo. Apri **Impostazioni di
   Sistema → Privacy e sicurezza**, scorri in basso e fai clic su **Apri comunque** accanto al messaggio su ReadMyMSG.

### Compilare dal codice sorgente

Requisiti: [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
git clone <indirizzo del repository>
cd ReadMyMSG
dotnet test ReadMyMSG.slnx           # esegue i test automatici
dotnet run --project src/ReadMyMsg   # avvia il programma
```

Pacchetti completi: `scripts/publish-windows.cmd`, `scripts/publish-linux.sh` oppure, su un Mac,
`scripts/publish-macos.sh`. Le versioni pubblicate sono create da GitHub Actions (`.github/workflows/release.yml`).

## Uso

- **Apri file…** (Ctrl+O) o **Apri cartella…**, oppure trascina file e cartelle sulla finestra.
  Spunta **Includi sottocartelle** prima di aprire una cartella per leggere anche le sottocartelle.
- Scrivi in **Cerca** (Ctrl+F) per filtrare l'elenco; devono essere presenti tutte le parole.
- Clic su un allegato per aprirlo, tasto destro per salvarlo. **Salva allegati…** li salva tutti.
- **Stampa…** (Ctrl+P) ed **Esporta PDF…** agiscono sul messaggio visualizzato.
- Cambia lingua con il pulsante 🌐 a destra nella barra.
- Se apri altri messaggi mentre ReadMyMSG è già aperto (per esempio con un doppio clic), il programma non
  si avvia una seconda volta: i messaggi si aprono in una nuova finestra del programma già aperto, oppure
  nella sua finestra se è ancora vuota. Più file aperti insieme compaiono in un unico elenco.

## Traduzioni

I testi dell'interfaccia sono in file gettext standard (`src/ReadMyMsg.Core/Locales/*.po`), facili da
tradurre con Poedit o qualsiasi editor PO. Vedi la [guida per i traduttori](CONTRIBUTING.md#translations).

Vorresti ReadMyMSG in un'altra lingua, oppure hai trovato un testo sbagliato o poco chiaro?
[Apri una segnalazione di traduzione](../../issues/new?template=translation.yml): ogni richiesta e segnalazione viene letta.

## Contribuire

Segnalazioni, idee, traduzioni e codice sono benvenuti: vedi [CONTRIBUTING.md](CONTRIBUTING.md).

## Donazioni

ReadMyMSG è gratuito e ogni funzione è disponibile per tutti. Se ti è utile, puoi sostenerne lo sviluppo con
una donazione volontaria: non sblocca nulla e il programma resta uguale per tutti.

- [Ko-fi](https://ko-fi.com/mrcabez): un contributo una tantum, con carta o PayPal, senza registrarti.
- [Liberapay](https://liberapay.com/mrCabez/): un contributo periodico (settimanale, mensile o annuale),
  tramite una piattaforma senza scopo di lucro.

Anche traduzioni, segnalazioni di errori e idee sono un aiuto prezioso.

## Licenza

ReadMyMSG è software libero: puoi ridistribuirlo e/o modificarlo secondo i termini della
[GNU General Public License](LICENSE), versione 3 o (a tua scelta) qualsiasi versione successiva.
Le versioni modificate devono restare libere con la stessa licenza.

Le librerie usate e le loro licenze sono elencate in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

"Microsoft" e "Outlook" sono marchi di Microsoft Corporation. ReadMyMSG è un progetto indipendente, non
affiliato né approvato da Microsoft; legge i file `.msg` seguendo la documentazione pubblica del formato.
