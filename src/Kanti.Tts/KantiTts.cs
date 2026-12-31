using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Kanti.Tts;

public enum KantiErrorCode
{
    Ok = 0,
    InvalidArg = -1,
    EmptyText = -2,
    Unspeakable = -3,
    OutOfMemory = -4,
    Aborted = -5,
    Io = -6,
    Internal = -7,
}

public sealed class KantiException : Exception
{
    public KantiErrorCode ErrorCode { get; }

    public KantiException(KantiErrorCode code, string message) : base(message)
    {
        ErrorCode = code;
    }
}

public static class KantiEngine
{
    public const int SampleRate = 24000;
    public const uint DefaultSeed = 0x5EED1234u;
    public const int Hop = 192;

    private const string LibName = "kanti";

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NativeStreamCallback(IntPtr pcm, nuint count, IntPtr user);

    static KantiEngine()
    {
        NativeLibrary.SetDllImportResolver(typeof(KantiEngine).Assembly, ResolveLibrary);
    }

    private static IntPtr ResolveLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName != LibName) return IntPtr.Zero;

        string? envPath = Environment.GetEnvironmentVariable("KANTI_LIB");
        if (!string.IsNullOrEmpty(envPath) && NativeLibrary.TryLoad(envPath, out IntPtr envHandle))
        {
            return envHandle;
        }
        if (NativeLibrary.TryLoad(libraryName, assembly, searchPath, out IntPtr defHandle))
        {
            return defHandle;
        }
        return IntPtr.Zero;
    }

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr kanti_version();

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr kanti_strerror(int err);

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int kanti_init();

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int kanti_say(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string text,
        uint seed,
        out IntPtr outPcm,
        out nuint outLen);

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int kanti_wav(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string text,
        uint seed,
        out IntPtr outWav,
        out nuint outLen);

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int kanti_wav_to_file(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string text,
        uint seed,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path);

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int kanti_stream(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string text,
        uint seed,
        NativeStreamCallback cb,
        IntPtr user);

    [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
    private static extern void kanti_free(IntPtr ptr);

    private static void ThrowIfError(int err)
    {
        if (err == 0) return;
        string msg = Marshal.PtrToStringUTF8(kanti_strerror(err)) ?? $"kanti error {err}";
        throw new KantiException((KantiErrorCode)err, msg);
    }

    public static string Version() => Marshal.PtrToStringUTF8(kanti_version()) ?? "1.0.1";

    public static void Init() => ThrowIfError(kanti_init());

    public static short[] Say(string text, uint seed = DefaultSeed)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new KantiException(KantiErrorCode.EmptyText, "text must not be empty");
        }
        int err = kanti_say(text, seed, out IntPtr ptr, out nuint len);
        if (err != 0)
        {
            if (ptr != IntPtr.Zero) kanti_free(ptr);
            ThrowIfError(err);
        }
        try
        {
            var result = new short[(int)len];
            Marshal.Copy(ptr, result, 0, result.Length);
            return result;
        }
        finally
        {
            kanti_free(ptr);
        }
    }

    public static byte[] Wav(string text, uint seed = DefaultSeed)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new KantiException(KantiErrorCode.EmptyText, "text must not be empty");
        }
        int err = kanti_wav(text, seed, out IntPtr ptr, out nuint len);
        if (err != 0)
        {
            if (ptr != IntPtr.Zero) kanti_free(ptr);
            ThrowIfError(err);
        }
        try
        {
            var result = new byte[(int)len];
            Marshal.Copy(ptr, result, 0, result.Length);
            return result;
        }
        finally
        {
            kanti_free(ptr);
        }
    }

    public static void WavToFile(string text, string path, uint seed = DefaultSeed)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(path);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new KantiException(KantiErrorCode.EmptyText, "text must not be empty");
        }
        ThrowIfError(kanti_wav_to_file(text, seed, path));
    }

    public static int Stream(string text, Func<short[], bool> onSamples, uint seed = DefaultSeed)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(onSamples);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new KantiException(KantiErrorCode.EmptyText, "text must not be empty");
        }
        Exception? captured = null;
        NativeStreamCallback cb = (pcmPtr, count, _) =>
        {
            try
            {
                var chunk = new short[(int)count];
                Marshal.Copy(pcmPtr, chunk, 0, chunk.Length);
                return onSamples(chunk) ? 0 : 1;
            }
            catch (Exception ex)
            {
                captured = ex;
                return 1;
            }
        };

        int r = kanti_stream(text, seed, cb, IntPtr.Zero);
        GC.KeepAlive(cb);
        if (captured != null) throw captured;
        if (r < 0) ThrowIfError(r);
        return r;
    }

    public static Task<short[]> SayAsync(string text, uint seed = DefaultSeed, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            var samples = new List<short>(48000);
            Stream(text, chunk =>
            {
                if (ct.IsCancellationRequested) return false;
                samples.AddRange(chunk);
                return true;
            }, seed);
            ct.ThrowIfCancellationRequested();
            return samples.ToArray();
        }, ct);
    }

    public static Task SpeakAsync(string text, uint seed = DefaultSeed, CancellationToken ct = default)
    {
        byte[] wav = Wav(text, seed);
        return Task.Run(async () =>
        {
            string tmp = Path.Combine(Path.GetTempPath(), $"kanti-{Guid.NewGuid():N}.wav");
            await File.WriteAllBytesAsync(tmp, wav, ct);
            try
            {
                string file;
                string args;
                if (OperatingSystem.IsMacOS()) { file = "afplay"; args = $"\"{tmp}\""; }
                else if (OperatingSystem.IsWindows()) { file = "powershell"; args = $"-NoProfile -Command \"(New-Object Media.SoundPlayer '{tmp}').PlaySync()\""; }
                else { file = "aplay"; args = $"-q \"{tmp}\""; }
                using var p = Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = false });
                if (p != null) await p.WaitForExitAsync(ct);
            }
            finally
            {
                try { File.Delete(tmp); } catch { }
            }
        }, ct);
    }
}
