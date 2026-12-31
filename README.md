# Kanti TTS for .NET

**Your C# program talks, without the cloud.** Text to speech (TTS) for C#, F# and Visual Basic with a small English voice in the package. No API key, no server and no model to download.

[![Type a sentence and hear it made in your browser](https://raw.githubusercontent.com/kantiai/kanti-tts/main/assets/card.png)](https://kantiai.com/?utm_source=nuget&utm_medium=listing)

[Hear it at kantiai.com](https://kantiai.com/?utm_source=nuget&utm_medium=listing) · [All toolkits](https://github.com/kantiai/kanti-sdk) · [A voice of your own](https://kantiai.com/for-products/)

## Start

1. Add our package feed once:

```sh
dotnet nuget add source https://raw.githubusercontent.com/kantiai/kanti-tts-dotnet/main/feed/index.json --name kanti
```

2. In your project folder:

```sh
dotnet add package Kanti.Tts --version 1.0.1
```

3. In your program:

```csharp
using Kanti.Tts;

KantiEngine.WavToFile("Your coffee is ready.", "kanti.wav");
```

It needs .NET 8 or later. The package has the library for Windows, macOS and Linux (also Alpine), on x64 and Arm.

It has `Say`, `Wav`, `WavToFile` and `Stream`, and `SayAsync` with a `CancellationToken`. Errors are a typed `KantiException`.

## Test

The test speaks 50 sentences with the package from the feed and compares every sample, on Windows and Linux, on x64 and Arm.

## Licence

Apache-2.0 for the code and the voice. Keep `LICENSE`, `NOTICE` and `CMUDICT-LICENSE` with every copy.
