namespace Syrinxia.Workers.Services;

/// <summary>Pure peak-extraction logic extracted from WaveformHandler for testability.</summary>
public static class WaveformCalculator
{
    /// <summary>Calculates <paramref name="peakCount"/> peak amplitudes from raw float32-LE PCM bytes.</summary>
    public static float[] CalculatePeaks(byte[] pcmBytes, int peakCount = 1000)
    {
        var samples = new float[pcmBytes.Length / 4];
        Buffer.BlockCopy(pcmBytes, 0, samples, 0, pcmBytes.Length);
        return CalculatePeaks(samples, peakCount);
    }

    /// <summary>Calculates <paramref name="peakCount"/> peak amplitudes from an array of float samples.</summary>
    public static float[] CalculatePeaks(float[] samples, int peakCount = 1000)
    {
        if (samples.Length == 0) return new float[peakCount];

        var chunkSize = Math.Max(1, samples.Length / peakCount);
        var peaks = new float[peakCount];

        for (var i = 0; i < peakCount; i++)
        {
            var start = i * chunkSize;
            var end = Math.Min(start + chunkSize, samples.Length);
            var maxAbs = 0f;
            for (var j = start; j < end; j++)
                maxAbs = Math.Max(maxAbs, Math.Abs(samples[j]));
            peaks[i] = Math.Clamp(maxAbs, 0f, 1f);
        }

        return peaks;
    }

    /// <summary>Reads raw PCM bytes from <paramref name="pcmPath"/> and delegates to <see cref="CalculatePeaks(byte[],int)"/>.</summary>
    public static float[] CalculatePeaksFromFile(string pcmPath, int peakCount = 1000)
        => CalculatePeaks(File.ReadAllBytes(pcmPath), peakCount);
}
