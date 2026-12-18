# Contributing to CaretVoice

## Reproduce an editor issue

Use the [local practice page](docs/prova.html) with a made-up sentence. Try both fields. Then test the same words in an empty draft in your target app. Leave the message unsent. Tell us which field worked, whether **Insert** appeared and whether the transcript was available in the panel. Include Windows, browser and app versions.

## Make a change

Build on Windows with the .NET 8 SDK and follow the [build instructions](README.md#build-from-source). Keep pull requests focused and include steps to verify your change. For UI work, include a screenshot using invented text. Do not commit models, recordings, local preferences or credentials.

| File | Responsibility |
| --- | --- |
| [Recorder.cs](src/Recorder.cs) | Capture mono PCM and measure input levels |
| [Speech.cs](src/Speech.cs) | Verify models, filter quiet samples and decode speech |
| [Target.cs](src/Target.cs) | Check the focused editor and insert Unicode text |
| [MainWindow.xaml.cs](src/MainWindow.xaml.cs) | Manage recording, review, shortcuts and the tray |
| [Pill.xaml.cs](src/Pill.xaml.cs) | Keep the floating mic interactive without taking keyboard focus |

## Before submitting

Run the [automated checks](README.md#run-the-checks). For changes to input handling, also verify cancellation, a focus change, selection replacement, protected fields with dummy data, and that Enter is never sent. For packaging changes, extract the archive to a clean folder and test with the network disconnected.

For a model integration test, prepare two 16 kHz mono signed 16-bit little-endian PCM clips. Include “station” in the English clip and “stazione” in the Italian clip. Run `dotnet run --project tests -c Release -- .\dist\CaretVoice-Windows\models .\english.raw .\italian.raw`. Keep both samples outside the repository.
