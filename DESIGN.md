# CaretVoice interface

The main window separates recording, the global shortcut and the editable transcript. The 560 × 644 layout scales down to fit smaller Windows work areas. Its 24-unit margins keep the same alignment across the recording and settings views.

| Role | Value |
| --- | --- |
| Window and editor | #FBFCFC and #FFFFFF |
| Primary and secondary text | #172524 and #526563 |
| Action and waveform | #106858 |
| Recording area | #E2F3ED |
| Floating toolbar | #152B27 |

Use Segoe UI Variable for headings and controls, Cascadia Mono for model names, and Fluent icons with accessible names. Keep recording, stopping and cancellation distinguishable through icons and text.

The idle waveform is static. Recording shows input peaks. Processing uses a regular pulse. A damped spring controls drag feedback, then stops rendering once the toolbar settles. Respect Windows animation preferences. The toolbar must leave keyboard focus in the target application.

If a destination cannot be verified, keep the draft available and offer **Insert**. Avoid automatically dismissing recovery controls or sending Enter.
