<div align="center">

<img src="docs/mark.svg" width="72" alt="">

# CaretVoice

**Offline voice typing for Windows 11**

Click a text field, press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>D</kbd> and speak.<br>
Press again to insert the transcript at your cursor. You decide when to send it.

[**Download CaretVoice 0.8.5 for Windows x64**](https://github.com/broimnothim/CaretVoice/releases/download/v0.8.5/CaretVoice-0.8.5-win-x64.zip) · [SHA-256](https://github.com/broimnothim/CaretVoice/releases/download/v0.8.5/SHA256SUMS.txt) · [Release notes](https://github.com/broimnothim/CaretVoice/releases/tag/v0.8.5)

~1.55 GB download · Runs on CPU · No account or API key

[![Windows checks](https://github.com/broimnothim/CaretVoice/actions/workflows/checks.yml/badge.svg)](https://github.com/broimnothim/CaretVoice/actions/workflows/checks.yml)
[![License](https://img.shields.io/badge/license-MIT-106858)](LICENSE)

<img src="docs/home-085.png" width="430" alt="CaretVoice with English selected and the floating microphone enabled">

</div>

## What's new in 0.8.5

- **English is ready on first launch.** The ZIP includes Parakeet V2. CaretVoice uses it for English dictation and for English phrases detected in a selection of languages.
- **Switch between English and Bangla** with <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>B</kbd> or a right-click on the floating mic between recordings.
- **Move the mic** by dragging it to the edge of your screen. The stop and cancel buttons now highlight within their rounded outlines.

## Start dictating

1. Quit any earlier version from the system tray. Extract the entire ZIP into a new folder. Keep the DLLs and `models` next to `CaretVoice.exe`.
2. Run `CaretVoice.exe`. Under **Settings → Spoken languages**, select your language and click **Apply selection**.
3. Open the included `Test.html`, click its text box and start recording with the mic or **Ctrl + Alt + D**. Allow microphone access for desktop apps if prompted.
4. Press the shortcut again to insert your words, or click **×** to discard the recording. Each recording can last up to two minutes.

The Windows x64 build is unsigned. Loading a model at the start of a recording can take several seconds. CaretVoice releases the model after transcription or cancellation to reduce idle memory use. If loading fails, check the extracted files and the [Visual C++ x64 Redistributable](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist).

## Choose how to switch languages

| What you want | What to select in Settings → Spoken languages |
| --- | --- |
| Dictate in one language | Click **Clear**, select one language and apply. This skips detection. |
| Switch manually between English and Bangla (বাংলা) | Start with either language. Between recordings, right-click the mic or press **Ctrl + Alt + B**. A brief label confirms the new language. |
| Detect English and Bangla automatically | Select **English + Bangla** and apply. The first manual switch from this pair selects English. Select the pair again to resume automatic detection. |
| Detect another combination | Select only the languages you speak and apply. The detector chooses among those languages. |

Pause about a second between languages. Short phrases and mid-sentence switches can be misclassified. **Bangla insertion replaces the clipboard contents** because it uses Ctrl+V. Turn on **Review before inserting** to copy the text yourself.

### Offline models

| Model | Used for | Availability |
| --- | --- | --- |
| Parakeet V2 | English | Included |
| Bangla Zipformer | Bangla | Included |
| Parakeet Ultra | Other supported European languages by default | Included |
| Whisper Base | Comparing the selected languages for automatic detection | Included |
| Parakeet V3 | Optional alternative for other European languages | Download in **Settings → Library** |

Dictation works offline. Optional model downloads require internet access and are verified against SHA-256 checksums. If V2 is missing, restore it in **Settings → Library**. CaretVoice won't silently substitute Ultra for English in the English + Bangla pair.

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

<img src="docs/settings-085.png" width="46%" alt="Recording settings"> <img src="docs/languages-085.png" width="46%" alt="Search and select spoken languages">

<img src="docs/writing-085.png" width="46%" alt="Writing settings and dictionary"> <img src="docs/library-085.png" width="46%" alt="Model library and session history">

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

The checks cover English and Bangla model selection, quick switching, text cleanup, silence, click rejection, noise attenuation, foreground retention and pause detection. See [Contributing](CONTRIBUTING.md) for speech and editor tests and [Security](SECURITY.md) for private reports.

## License

CaretVoice source code is [MIT licensed](LICENSE). Parakeet models and Parakeet Ultra conversion are distributed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The Apache 2.0 Bengali Zipformer files are sherpa-onnx's export of Alpha Cephei's Vosk Bengali model; see the bundled model card and [third-party credits](THIRD_PARTY.md) for runtime and license details.
