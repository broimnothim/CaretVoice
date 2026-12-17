# CaretVoice

**Dettatura offline per Windows 11.** Posiziona il cursore in un messaggio, premi **Ctrl + Alt + D**, parla e premi ancora la stessa combinazione. CaretVoice trascrive sul PC e prova a digitare nel campo iniziale. Il messaggio resta una bozza.

[English](README.md) · [Contribuire](CONTRIBUTING.md) · [Compatibilità](docs/compatibilita.md) · [Licenze](THIRD_PARTY.md)

<img src="docs/home.png" alt="Finestra di CaretVoice con avvio della dettatura, scorciatoia e ultima trascrizione" width="460">

## Prima prova

1. Estrai l’intero pacchetto Windows. Tieni `models` e `runtimes` accanto a `CaretVoice.exe`. Se hai scaricato il codice sorgente, segui la sezione di compilazione.
2. Avvia `CaretVoice.exe`. Posiziona il cursore in un campo di testo, fai clic sul microfono flottante e parla. Premi il quadrato per scrivere direttamente nel campo. Se inizi con **Start dictation** dal pannello, puoi selezionare la destinazione mentre parli e fermare dalla barra flottante.
3. Per provare la scrittura in un’altra app, apri `Test.html` dal pacchetto o [la pagina di test](docs/prova.html) dal repository locale. Clicca in un campo. Premi **Ctrl + Alt + D** una volta per cominciare e un’altra per finire. In alternativa usa il microfono flottante.
4. Lascia il cursore sul messaggio fino al termine. Se compare **Insert**, clicca nel campo desiderato e poi premi **Insert**. La X conserva la bozza nel pannello. Controlla il testo prima di inviarlo.

Il microfono usa il dispositivo predefinito. Ogni registrazione termina al più tardi dopo due minuti. Sulla barra flottante il quadrato ferma e trascrive, la X annulla. Puoi trascinare la barra da qualsiasi punto, anche dall’icona. L’animazione segue le preferenze di Windows.

<img src="docs/active-pill.png" alt="Microfono flottante durante una dettatura" width="220">

L’ingranaggio apre le [impostazioni](docs/settings.png). Scegli italiano, rilevamento automatico, inglese, spagnolo, francese, tedesco o portoghese. **Whisper Small** è l’opzione iniziale. Sui PC più lenti prova **Base**. Il tempo dipende da processore, carico e durata del parlato.

La X del pannello lo nasconde e mantiene disponibile la scorciatoia. Per riaprirlo fai clic sull’icona accanto all’orologio o avvia nuovamente CaretVoice. Per chiudere scegli **Quit** dal menu dell’icona.

## Compatibilità e riservatezza

- Windows 11 x64, processore con AVX, AVX2, FMA e F16C, [Visual C++ Redistributable x64](https://learn.microsoft.com/it-it/cpp/windows/latest-supported-vc-redist) per Visual Studio 2022 o successivo. Vedi i [requisiti di Whisper.net](https://github.com/sandrohanea/whisper.net#whispernetruntime). Per il pacchetto portatile non serve installare l’SDK.
- Nessun account, servizio a pagamento o richiesta di rete per dettare. L’app elabora l’audio in memoria e conserva nel pannello solo l’ultimo risultato. Salva le preferenze in `%LOCALAPPDATA%\CaretVoice\settings.json`.
- La digitazione usa [SendInput](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-sendinput) e non usa gli appunti. Solo **Copy** sostituisce gli appunti. Windows e l’app di destinazione possono conservare o sincronizzare il testo.
- CaretVoice controlla la finestra e, tramite UI Automation, l’identità del campo. Se il controllo fallisce, il testo resta nel pannello. Questi controlli dipendono dall’app. Una conversazione che cambia nello stesso editor può mantenere gli stessi identificatori. Per contenuti sensibili attiva **Review before inserting**.
- La compatibilità varia con app, browser e privilegi. I campi protetti, gli editor personalizzati e i programmi avviati come amministratore possono bloccare la digitazione. Controlla sempre nomi, orari e numeri.
- Se il microfono non si apre, verifica in Windows **Impostazioni → Privacy e sicurezza → Microfono** l’accesso per le app desktop. Se la scorciatoia è occupata, cambiala nell’ingranaggio.

## Compilazione

Su Windows con .NET SDK 8.0.427, PowerShell e curl, dalla cartella del progetto esegui

```powershell
.\build.ps1
.\dist\CaretVoice-Windows\CaretVoice.exe
```

Lo script ripristina i pacchetti NuGet, pubblica il programma con .NET incluso e scarica una volta i [due modelli quantizzati](https://huggingface.co/ggerganov/whisper.cpp) in `.cache/models` (circa 250 MB totali). Verifica gli hash SHA-256 prima di copiarli. Per compilazioni successive scegli una cartella nuova con `-Destination`. Il programma controlla di nuovo il modello al caricamento. Evita di committare binari e registrazioni.

## Verifiche

```powershell
dotnet run --project tests -c Release
dotnet run --project tests -c Release -- --input
```

Il secondo comando apre un modulo locale e richiede che rimanga in primo piano. Verifica accenti, cambio campo e riconoscimento del campo password. Per una prova senza microfono, usa un WAV PCM mono a 16 kHz, 16 bit, lungo al massimo 120 secondi.

```powershell
.\dist\CaretVoice-Windows\CaretVoice.exe --wav .\prova.wav | Out-String
```

Il comando scrive sullo standard output in UTF-8. Il codice di uscita è 0 per il testo riconosciuto, 2 per risultato vuoto e 1 per errore. Per provare entrambi i modelli, il test opzionale accetta audio PCM grezzo con gli stessi parametri e una frase italiana che contenga la parola “stazione”.

```powershell
dotnet run --project tests -c Release -- .\.cache\models .\stazione.raw
```

## Progetto

La prima versione privilegia la dettatura a fine registrazione. Il motore è [Whisper](https://github.com/openai/whisper) tramite [Whisper.net](https://github.com/sandrohanea/whisper.net) e [whisper.cpp](https://github.com/ggml-org/whisper.cpp). L’interfaccia è scritta in C# e WPF. Il flusso di utilizzo prende spunto da [Yapper](https://itsyapper.com/). CaretVoice è un progetto indipendente.

Codice sotto [licenza MIT](LICENSE). Vedi anche [linee guida di design](DESIGN.md) e [segnalazioni riservate](SECURITY.md).
