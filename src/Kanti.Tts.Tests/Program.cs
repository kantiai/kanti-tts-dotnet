using Kanti.Tts;

static uint Fnv1aShorts(short[] pcm, uint sum = 2166136261u)
{
    foreach (short s in pcm)
    {
        ushort v = unchecked((ushort)s);
        sum = unchecked((sum ^ (uint)(v & 0xFF)) * 16777619u);
        sum = unchecked((sum ^ (uint)(v >> 8)) * 16777619u);
    }
    return sum;
}

static uint Fnv1aBytes(ReadOnlySpan<byte> buf)
{
    uint sum = 2166136261u;
    foreach (byte b in buf)
    {
        sum = unchecked((sum ^ b) * 16777619u);
    }
    return sum;
}

string sentPath = args.Length > 0 ? args[0] : "../test/sentences.txt";
string expPath = args.Length > 1 ? args[1] : "../test/expected.txt";

if (KantiEngine.SampleRate != 24000 || KantiEngine.DefaultSeed != 0x5EED1234u)
    throw new Exception("metadata mismatch");

// Empty text error
try
{
    KantiEngine.Say("   \t\n");
    throw new Exception("expected KantiException");
}
catch (KantiException ex) when (ex.ErrorCode == KantiErrorCode.EmptyText) { }

// Abort check
int abortCalls = 0;
try
{
    KantiEngine.Stream("Hello, welcome to Kanti.", _ =>
    {
        abortCalls++;
        return false;
    });
    throw new Exception("expected KantiException on abort");
}
catch (KantiException ex) when (ex.ErrorCode == KantiErrorCode.Aborted && abortCalls == 1) { }

string[] sentences = File.ReadAllLines(sentPath);
string[] expectedLines = File.ReadAllLines(expPath);
if (sentences.Length != 50 || expectedLines.Length != 50)
    throw new Exception($"expected 50 lines, got {sentences.Length}/{expectedLines.Length}");

for (int i = 0; i < 50; i++)
{
    string line = sentences[i];
    string[] parts = expectedLines[i].Split(' ', StringSplitOptions.RemoveEmptyEntries);
    int idx = int.Parse(parts[0]);
    int expN = int.Parse(parts[1]);
    uint expH = uint.Parse(parts[2]);

    short[] pcm = KantiEngine.Say(line);
    if (pcm.Length != expN || Fnv1aShorts(pcm) != expH)
        throw new Exception($"Say mismatch line {idx}");

    uint sh = 2166136261u;
    int sn = KantiEngine.Stream(line, chunk =>
    {
        sh = Fnv1aShorts(chunk, sh);
        return true;
    });
    if (sn != expN || sh != expH)
        throw new Exception($"Stream mismatch line {idx}");

    byte[] wav = KantiEngine.Wav(line);
    if (wav.Length != 44 + expN * 2 || Fnv1aBytes(wav.AsSpan(44)) != expH)
        throw new Exception($"Wav mismatch line {idx}");
}

// Concurrent async check
var t1 = KantiEngine.SayAsync(sentences[0]);
var t2 = KantiEngine.SayAsync(sentences[1]);
var r1 = await t1;
var r2 = await t2;
uint h1 = uint.Parse(expectedLines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries)[2]);
uint h2 = uint.Parse(expectedLines[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)[2]);
if (Fnv1aShorts(r1) != h1 || Fnv1aShorts(r2) != h2)
    throw new Exception("async mismatch");

Console.WriteLine($"kanti-dotnet: 50 of 50 sentences match sample for sample (libkanti {KantiEngine.Version()})");
