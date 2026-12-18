<div align="center">

<img src="docs/mark.svg" width="72" alt="">

# CaretVoice

**Offline voice typing for Windows 11**

Click a text field. Press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>D</kbd>, speak, then press again.<br>
CaretVoice types at the cursor and leaves the message for you to send.

[**Download for Windows x64**](https://github.com/broimnothim/CaretVoice/releases/download/v0.3.0/CaretVoice-0.3.0-win-x64.zip) · [Release notes](https://github.com/broimnothim/CaretVoice/releases) · [Italiano](README.it.md)

[![Watch the 20-second demo](docs/CaretVoice-demo.gif)](docs/CaretVoice.mp4)`r`n`r`n[Download the full MP4 demo](https://github.com/broimnothim/CaretVoice/raw/refs/heads/main/docs/CaretVoice.mp4) · Animated demo with synthetic speech and a real CaretVoice transcript; processing time shortened.`r`n`r`nMusic: Sascha Ende, “Happy Beats / Business Moves, Vol. 12” (excerpt), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).`r`n`r`n[![Windows checks](https://github.com/broimnothim/CaretVoice/actions/workflows/checks.yml/badge.svg)](https://github.com/broimnothim/CaretVoice/actions/workflows/checks.yml)
[![License](https://img.shields.io/badge/license-MIT-106858)](LICENSE)

<img src="docs/home.png" width="444" alt="CaretVoice ready to dictate, with the global shortcut and editable transcript">

</div>

## Try it in a minute

1. **Extract the entire ZIP** and run `CaretVoice.exe`. The portable download includes the .NET runtime and both speech models. Leave `models` and `runtimes` beside the executable.
2. Open **Settings → Spoken language** and select the language you speak. The interface stays in English.
3. Open **Test.html** from the extracted folder. Click in either field and try the shortcut. You can also use the floating microphone.
4. Stop recording to transcribe. Review the result in place or edit it under **Latest transcript**.

Each recording can last up to two minutes. Transcription starts when recording stops. The square on the toolbar finishes a recording. The × cancels it.

<div align="center">
<img src="docs/active-pill.png" width="290" alt="Floating toolbar with stop, input level, elapsed time and cancel controls">
</div>

**Requirements** — Windows 11 x64, a microphone, an x64 CPU with AVX, AVX2, FMA and F16C, and the [Visual C++ x64 Redistributable](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist) for Visual Studio 2022 or newer. A dedicated GPU is optional. This release is unsigned. The [SHA-256 checksum](https://github.com/broimnothim/CaretVoice/releases/download/v0.3.0/CaretVoice-0.3.0-win-x64.zip.sha256) is available alongside the ZIP.

## Make it yours

| To do this | Use this control |
| --- | --- |
| Dictate without opening the window | Press the global shortcut or click the floating mic. Drag the mic to move it. |
| Change a shortcut that another app uses | **Settings → Start and stop shortcut** |
| Get a faster result on a busy CPU | Choose **Whisper Base**. **Whisper Small** is the default for accuracy. |
| Review sensitive text before inserting it | Enable **Review before inserting**. Edit the result and use **Copy** when ready. |
| Switch languages | Choose English, Italian, Spanish, French, German, Portuguese or **Auto-detect**. |
| Keep dictation available in the background | Close the main window. To exit completely, right-click the tray icon and choose **Quit**. |

<details>
<summary>See the settings window</summary>

<img src="docs/settings.png" width="420" alt="Spoken language, on-device model, keyboard shortcut and review mode">

</details>

## Where the text goes

CaretVoice checks the focused window and field through Windows UI Automation. It sends Unicode keystrokes to the original field without pressing Enter. **If the field can’t be confirmed**, click where you want the text and choose **Insert** on the floating toolbar. **Copy** is available if an editor blocks simulated typing.

Text insertion has been tested in a Windows text box, a Chrome text area, a browser-based rich text editor and Brave’s address bar. Individual chat clients and elevated windows can behave differently. A conversation switch inside the same editor may keep the same field identifier. Check the recipient, names and numbers before sending.

| Symptom | What to try |
| --- | --- |
| The microphone won’t start | Check the default Windows input and allow desktop apps under **Privacy & security → Microphone**. |
| Model missing or damaged | Extract the whole release ZIP again. The green GitHub **Code** button downloads source files only. |
| No text in a specific app | Try the offline test page, then use **Insert** or **Copy**. Report the app version and field type using the [compatibility template](https://github.com/broimnothim/CaretVoice/issues/new?template=compatibility.md). |

## What stays on your PC

Whisper runs on the CPU. Dictation works offline, with no account, API key or usage quota. The app buffers microphone audio in memory, keeps one editable transcript for the current session and saves preferences in `%LOCALAPPDATA%\CaretVoice\settings.json`.

Automatic typing leaves your clipboard untouched. Choosing **Copy** uses the Windows clipboard, which may have history or syncing enabled. The destination app can store or transmit inserted text.

## Build from source

On Windows, install [.NET SDK 8.0.427](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) and use PowerShell with Git and curl available. The [SDK version](global.json) matches the dependencies in the NuGet lock file.

```powershell
git clone https://github.com/broimnothim/CaretVoice.git
Set-Location CaretVoice
.\build.ps1
.\dist\CaretVoice-Windows\CaretVoice.exe
```

The build restores locked NuGet packages and downloads approximately 250 MB of [quantized Whisper models](https://huggingface.co/ggerganov/whisper.cpp) into `.cache/models`. It checks SHA-256 digests before packaging. Use a fresh destination for a subsequent build, for example `.\build.ps1 -Destination .\dist\second-build`.

### Run the checks

```powershell
dotnet run --project tests -c Release
dotnet run --project tests -c Release -- --input
```

The first command tests audio filtering and text normalization. The second opens a local test window. Keep it in the foreground to verify Unicode insertion, cursor placement, focus changes and password field handling.

### Transcribe a WAV file

```powershell
.\dist\CaretVoice-Windows\CaretVoice.exe --wav .\sample.wav | Out-String
```

Use a 16 kHz, 16-bit mono PCM WAV file up to 120 seconds long. Text goes to standard output in UTF-8. Exit codes are `0` for success, `1` for an error and `2` for an empty result.

## Contributing

Start with the [contribution guide](CONTRIBUTING.md). Reports about editors that behave differently are particularly useful. Use invented text and leave personal recordings out of issues.

The app uses C# and WPF, [NAudio](https://github.com/naudio/NAudio), [Whisper.net](https://github.com/sandrohanea/whisper.net) and [whisper.cpp](https://github.com/ggml-org/whisper.cpp). See [third-party notices](THIRD_PARTY.md) for the model and library licenses.

[MIT license](LICENSE) · [Security reporting](SECURITY.md) · [Design notes](DESIGN.md)
