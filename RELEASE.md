## Offline dictation for Windows 11 x64

Download **CaretVoice-0.5.0-win-x64.zip**, quit any previous version from the tray, extract the entire folder and start **CaretVoice.exe**. The Windows ZIP includes both speech models. A SHA-256 checksum is attached. The build is unsigned.

- **Noise reduction** is on by default and independent of live captions. It reduces steady background noise in both preview and final audio. This addresses [#1](https://github.com/broimnothim/CaretVoice/issues/1). Other voices and sudden noises can still be picked up.
- **NVIDIA Parakeet** replaces Whisper. English uses V2. Auto-detect and all other language choices use V3 with automatic recognition across 25 European languages.
- **Live captions** display a rolling draft as you speak. Turn them off to reduce CPU usage.
- **Auto-stop** can finish a dictation after about two seconds of silence.
- **New interface** with an editable transcript and separate recording preferences.

Wait for the model to load. Click a field, press **Ctrl + Alt + D**, speak and press again. The final pass types the result once. Use **Review before inserting** to check it first. Try the included **Test.html** locally.

Model files are larger than in 0.3.0. Keep the new models folder with the new executable. See [component credits](https://github.com/broimnothim/CaretVoice/blob/v0.5.0/THIRD_PARTY.md) for licenses.
