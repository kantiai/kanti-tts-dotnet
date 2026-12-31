# Kanti TTS for .NET

**A small English voice that speaks offline, 254 KB.** Text to speech (TTS) for C#, F# and Visual Basic, with the engine and the voice in the package. No API key, no server and no model to download.

[![Type a sentence and hear it made in your browser](https://raw.githubusercontent.com/kantiai/kanti-tts/main/assets/card.png)](https://kantiai.com/?utm_source=nuget&utm_medium=listing)

[Hear it at kantiai.com](https://kantiai.com/?utm_source=nuget&utm_medium=listing) · [All toolkits](https://github.com/kantiai/kanti-sdk) · [A voice of your own](https://kantiai.com/for-products/)

## Install

```sh
dotnet add package Kanti.Net
```

It needs .NET 8 or later and carries the library for Windows, macOS and Linux (also Alpine), on x64 and Arm. To use your own build set `KANTI_LIB` to its full path.

It has `Say`, `Wav`, `WavToFile` and `Stream`, and `SayAsync` with a `CancellationToken`. Errors are a typed `KantiException`.

## Example

```csharp
using Kanti.Tts;

KantiEngine.WavToFile("Your coffee is ready.", "kanti.wav");
```

## Build from source and test

```sh
make -C languages/c
KANTI_LIB="$(pwd)/languages/c/build/libkanti.dylib" dotnet run --project languages/dotnet/Kanti.Tts.Tests -- languages/test/sentences.txt languages/test/expected.txt
```

## Licence

Apache-2.0. `LICENSE`, `NOTICE`, and `CMUDICT-LICENSE` are part of the package. Keep them with every copy.
