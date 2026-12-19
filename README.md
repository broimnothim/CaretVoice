<div align="center">

<img src="docs/mark.svg" width="72" alt="">

# CaretVoice

**Offline voice typing for Windows 11**

Put the cursor in a text box. Press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>D</kbd>, speak, then press again.<br>
CaretVoice types the finished transcript and leaves the message for you to send.

[**Download CaretVoice 0.6.0 for Windows x64**](https://github.com/broimnothim/CaretVoice/releases/download/v0.6.0/CaretVoice-0.6.0-win-x64.zip) · [Optional Parakeet Ultra model pack](https://github.com/broimnothim/CaretVoice/releases/download/v0.6.0/CaretVoice-0.6.0-Parakeet-Ultra.zip) · [SHA-256](https://github.com/broimnothim/CaretVoice/releases/download/v0.6.0/SHA256SUMS.txt) · [Releases](https://github.com/broimnothim/CaretVoice/releases)

[![Windows checks](https://github.com/broimnothim/CaretVoice/actions/workflows/checks.yml/badge.svg)](https://github.com/broimnothim/CaretVoice/actions/workflows/checks.yml)
[![License](https://img.shields.io/badge/license-MIT-106858)](LICENSE)

<img src="docs/home-05.png" width="430" alt="CaretVoice dictation panel with an editable transcript and floating microphone">

</div>

> **Version 0.6.0** adds optional Parakeet Ultra recognition and Bangla dictation with Zipformer. Select Bangla under Spoken language to switch automatically. Ultra can be installed from its separate model pack.


## Start dictating

1. Download the Windows ZIP from **Releases**. It includes the .NET runtime and English, multilingual European, and Bangla speech models. The source archive does not include models. Parakeet Ultra is an optional additional download.
2. Quit any earlier version from the tray. Extract the whole ZIP to a new folder, keeping `models` next to `CaretVoice.exe`.
3. Start `CaretVoice.exe` and choose your spoken language in Settings. The model loads when dictation starts and is released after transcription or cancellation, reducing idle memory use. Loading may take several seconds on each dictation.
4. Try the shortcut or floating mic in the included `Test.html`. Each recording can last up to two minutes. Stop to insert, or cancel with ×.

The unsigned Windows x64 build runs on the CPU. Enable microphone access for desktop apps. If model loading fails, check the extracted files and the [Visual C++ x64 Redistributable](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist).

## Bangla and Parakeet Ultra

**Bangla (বাংলা)** is included in the Windows download. Choose **Settings → Spoken language → Bangla (Bengali)**. CaretVoice switches to Zipformer automatically for live captions and the final transcript. Select another language to return to Parakeet.

**Parakeet Ultra** is optional. Quit CaretVoice from the tray, download the Ultra pack above and merge its `models` folder into the folder containing `CaretVoice.exe`. Check that `models/ultra/encoder.int8.onnx` exists. Restart CaretVoice, choose a supported European language and select **Settings → On-device model → Parakeet Ultra**.

## What's new in 0.6.0

| Setting | What it does |
| --- | --- |
| **Noise reduction** | Reduces steady background sounds such as fans before preview and final recognition. Enabled by default. Overlapping voices and sudden noises can still come through. |
| **Live captions** | Shows a rolling draft of the last nine seconds while you speak. The final pass processes the full recording. Turn previews off on a busy CPU and keep noise reduction on. |
| **Spoken language** | English uses NVIDIA Parakeet TDT 0.6B V2. Bangla uses the Bengali Zipformer model. Auto-detect and other European languages use V3 across 25 languages. Selecting a language in V3 does not force the output language. |
| **Parakeet Ultra** | Optional multilingual model pack based on Parakeet V3. Extract its `models` folder into the CaretVoice folder to enable it in settings. |
| **Auto-stop** | Finishes after about two seconds of silence following speech. Background noise can delay it. |
| **Review before inserting** | Keeps the result in the panel for editing and copying. |

<details>
<summary>See the settings window</summary>

<img src="docs/settings-06.png" width="430" alt="Separate Live captions and Noise reduction switches, language and review options">

</details>

## Where the text goes

CaretVoice checks the focused editor using Windows UI Automation. It inserts the final text once using Unicode keystrokes, without pressing Enter. If the destination cannot be confirmed, focus the field and choose **Insert** on the floating mic, or use **Copy**. Some editors and elevated windows block simulated typing. A conversation switch inside the same field can go undetected. Check the recipient and transcript before sending.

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
