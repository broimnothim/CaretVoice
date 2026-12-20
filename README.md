<div align="center">

<img src="docs/mark.svg" width="72" alt="">

# CaretVoice

**Offline voice typing for Windows 11**

Put the cursor in a text box. Press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>D</kbd>, speak, then press again.<br>
CaretVoice types the finished transcript and leaves the message for you to send.

[**Download CaretVoice 0.8.3 for Windows x64**](https://github.com/broimnothim/CaretVoice/releases/download/v0.8.3/CaretVoice-0.8.3-win-x64.zip) · [SHA-256](https://github.com/broimnothim/CaretVoice/releases/download/v0.8.3/SHA256SUMS.txt) · [Releases](https://github.com/broimnothim/CaretVoice/releases)

[![Windows checks](https://github.com/broimnothim/CaretVoice/actions/workflows/checks.yml/badge.svg)](https://github.com/broimnothim/CaretVoice/actions/workflows/checks.yml)
[![License](https://img.shields.io/badge/license-MIT-106858)](LICENSE)

<img src="docs/home-083.png" width="430" alt="CaretVoice dictation panel with an editable transcript and recording controls">

</div>

## Offline language detection

In 0.8.3, open Settings → Spoken languages. Select **English + Bangla** and click **Apply selection** to restrict detection to those two languages. English uses Parakeet V2, Bangla uses Zipformer. If V2 is missing, download it once from Settings → Library. Bilingual mode never substitutes Ultra. Select Clear and tick just English or Bangla to skip detection entirely.

Pause about a second between languages. Short phrases and mid-sentence switches can be misclassified. In other multi-language selections, CaretVoice compares Whisper Base scores among the selected languages for routing, then Zipformer handles Bangla and Parakeet Ultra handles European speech. Ultra can still produce words in other languages. Bangla insertion uses Ctrl+V and replaces clipboard contents. Enable review mode to avoid automatic clipboard writes.


## Start dictating

1. Extract the Windows build or build from source. The executable needs its models folder.
2. Quit any earlier version from the tray. Extract the whole ZIP to a new folder, keeping `models` next to `CaretVoice.exe`.
3. Start `CaretVoice.exe` and choose your spoken language in Settings. The model loads when dictation starts and is released after transcription or cancellation, reducing idle memory use. Loading may take several seconds on each dictation.
4. Try the shortcut or floating mic in the included `Test.html`. Each recording can last up to two minutes. Stop to insert, or cancel with ×.

The unsigned Windows x64 build runs on the CPU. Enable microphone access for desktop apps. If model loading fails, check the extracted files and the [Visual C++ x64 Redistributable](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist).

## Bangla and Parakeet Ultra

**Bangla (বাংলা)** is included in the Windows download. Choose **Settings → Spoken languages → Clear → Bangla (Bengali) → Apply selection**. CaretVoice switches to Zipformer automatically for live captions and the final transcript. Select another language to return to Parakeet.

**Parakeet Ultra** is the default for 25 European languages. Open **Settings → Library** to download Parakeet V2 (English, 482 MB) or V3 (multilingual, 488 MB). Downloads come directly from the sherpa-onnx GitHub release. The app verifies SHA-256 before extracting into `%LOCALAPPDATA%\CaretVoice\models`. Select a single European language and choose an installed model under **Speech model**. V2 is for English. V3 is available for other European languages.

## Settings → Writing

- **Code dictation** converts a whole recording beginning with snake case, camel case, Pascal case or kebab case. For example, “camel case active user ID” becomes `activeUserId`.
- **Review in terminals** keeps dictation in the panel for recognized Windows Terminal, PowerShell and Command Prompt processes. Embedded terminals in other apps may not be recognized.

- **Personal dictionary** applies literal replacements to the final result. Enter one rule per line, such as `carrot voice => CaretVoice`. Rules are stored in the local settings file.
- **Voice corrections** are optional. Say “scratch that” or “cancella ultima frase” to discard the preceding sentence in the current recording. Say “insert comma” or “inserisci virgola” for punctuation. Commands never edit earlier messages.
- **Session history** is off by default. When enabled, it keeps up to ten final transcripts in memory. Under **Settings → Library**, select a result to copy it. Clear the list, turn history off or quit from the tray to discard the history.

## Recording settings

| Setting | What it does |
| --- | --- |
| **Noise reduction** | Reduces steady background sounds such as fans before preview and final recognition. Enabled by default. Overlapping voices and sudden noises can still come through. |
| **Live captions** | Shows a rolling draft of the last nine seconds while you speak. The final pass processes the full recording. Turn previews off on a busy CPU and keep noise reduction on. |
| **Auto-stop** | Finishes after about two seconds of silence following speech. Background noise can delay it. |
| **Review before inserting** | Keeps the result in the panel for editing and copying. |

<details>
<summary>Recording, languages, writing and the model library</summary>

<img src="docs/settings-083.png" width="46%" alt="Recording settings"> <img src="docs/languages-083.png" width="46%" alt="Search and select spoken languages">

<img src="docs/writing-083.png" width="46%" alt="Writing settings and dictionary"> <img src="docs/library-083.png" width="46%" alt="Model library and session history">

</details>

## Where the text goes

CaretVoice checks the focused editor using Windows UI Automation. It inserts the final text once using Unicode keystrokes or Ctrl+V for Bangla, without pressing Enter. If the destination cannot be confirmed, focus the field and choose **Insert** on the floating mic, or use **Copy**. Some editors and elevated windows block simulated typing. A conversation switch inside the same field can go undetected. Check the recipient and transcript before sending.

Speech processing is local. No account, API key or cloud transcription service is required. The app keeps captured audio in memory and saves preferences in `%LOCALAPPDATA%\CaretVoice\settings.json`. Closing the panel leaves the app in the system tray. Right-click its icon and select **Quit** to exit.

## 20-second demo

[![Watch the 20-second demo](docs/CaretVoice-demo.gif)](docs/CaretVoice.mp4)

[Download the MP4](https://github.com/broimnothim/CaretVoice/raw/refs/heads/main/docs/CaretVoice.mp4). This animation shows an earlier build with synthetic speech, a real transcript and shortened processing time.

Music by Sascha Ende, “Happy Beats / Business Moves, Vol. 12” (edited excerpt), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

## Build from source

On Windows x64, install the SDK in [global.json](global.json). Run PowerShell from the repository root with a fresh output directory.

```powershell
.\build.ps1
.\dist\CaretVoice-Windows\CaretVoice.exe
```

The script restores locked packages, publishes a self-contained executable and verifies all downloaded model files and archives against pinned SHA-256 hashes. Initial setup needs internet access and several GB of free space. Cached archives are reused on subsequent builds. Use `-Destination` to choose another output folder.

## Run the checks

```powershell
dotnet run --project tests -c Release
```

The checks cover text cleanup, silence, click rejection, noise attenuation, foreground retention and pause detection. See [Contributing](CONTRIBUTING.md) for speech and editor tests and [Security](SECURITY.md) for private reports.

## License

CaretVoice source code is [MIT licensed](LICENSE). Parakeet models and Parakeet Ultra conversion are distributed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The Apache 2.0 Bengali Zipformer files are sherpa-onnx's export of Alpha Cephei's Vosk Bengali model; see the bundled model card and [third-party credits](THIRD_PARTY.md) for runtime and license details.
