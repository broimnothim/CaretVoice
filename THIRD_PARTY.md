# Component credits

CaretVoice code is MIT licensed. Model files are separate works.

NVIDIA Parakeet TDT 0.6B V2 (English) and V3 (25 European languages), copyright NVIDIA, distributed under [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). ONNX conversion and INT8 quantization by the [sherpa-onnx project](https://github.com/k2-fsa/sherpa-onnx/releases/tag/asr-models). Model weights downloaded unchanged from those conversions. Example audio omitted. Model cards are included in each model directory.

- [V2 original](https://huggingface.co/nvidia/parakeet-tdt-0.6b-v2)
- [V3 original](https://huggingface.co/nvidia/parakeet-tdt-0.6b-v3)
- [sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx) 1.13.8, Apache 2.0
- [ONNX Runtime](https://github.com/microsoft/onnxruntime), MIT
- [NAudio](https://github.com/naudio/NAudio) 2.2.1, MIT
- .NET 8 and WPF, MIT

See the licenses directory and NuGet lockfile.

- [Moondream Parakeet Ultra](https://huggingface.co/moondream/parakeet-ultra) based on NVIDIA Parakeet V3. [INT8 conversion by leogaudin](https://huggingface.co/leogaudin/sherpa-onnx-nemo-parakeet-ultra-int8), CC BY 4.0.
- [Alpha Cephei Vosk Bengali](https://huggingface.co/alphacep/vosk-model-small-streaming-bn), Apache 2.0 (license text in licenses/sherpa-onnx.txt). The bundled streaming Zipformer ONNX files are the sherpa-onnx export listed in its [ASR model archive](https://github.com/k2-fsa/sherpa-onnx/releases/tag/asr-models); the bundled model README identifies the source model. Parakeet V2, Parakeet Ultra and Zipformer are bundled. V3 is an optional download.
Language detection uses Whisper Base Q5_1 from ggerganov/whisper.cpp with Whisper.net.Runtime 1.9.1, whisper.cpp and ggml. See licenses for MIT notices.
