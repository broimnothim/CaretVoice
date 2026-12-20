# CaretVoice 0.8.0

Open Settings → Choose languages to enable offline detection. English and Bangla are preselected. For the full set, select Auto · All 26 languages. Pause for about one second between languages. Short phrases and mid-sentence switches can be misclassified. Whisper Base scores candidate languages, then Zipformer handles Bangla and Parakeet Ultra handles European speech. Parakeet may still produce other languages. This mode uses more CPU and memory. Bangla insertion uses Ctrl+V and replaces the clipboard contents. Enable review mode to avoid automatic clipboard writes.

Fixed corrupted Bangla insertion in compatible Unicode text fields.

Extract the Windows x64 ZIP to a new folder. Keep the models folder next to CaretVoice.exe.

- Parakeet Ultra and Bangla Zipformer are included for offline use.
- Download Parakeet V2 and V3 separately under Settings → Library. CaretVoice verifies each download before installation.
- Use Settings → Writing to dictate code identifiers, review terminal dictation, add personal replacements, correct the current recording by voice and optionally keep the last ten results in memory until you quit.

This build is unsigned. No account is required for dictation.
