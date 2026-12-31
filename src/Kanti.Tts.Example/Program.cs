using Kanti.Tts;

string text = args.Length > 0 ? args[0] : "Your coffee is ready.";
string outPath = args.Length > 1 ? args[1] : "kanti.wav";
KantiEngine.WavToFile(text, outPath);
Console.WriteLine($"Wrote {outPath} (kanti {KantiEngine.Version()}, {KantiEngine.SampleRate} Hz)");
