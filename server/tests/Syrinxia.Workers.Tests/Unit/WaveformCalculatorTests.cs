using Shouldly;
using Syrinxia.Workers.Services;

namespace Syrinxia.Workers.Tests.Unit;

public class WaveformCalculatorTests
{
    // ── Edge cases ────────────────────────────────────────────────────────────

    [Fact]
    public void CalculatePeaks_EmptyFloatSamples_ReturnsZeroArray()
    {
        var peaks = WaveformCalculator.CalculatePeaks(Array.Empty<float>(), peakCount: 1000);

        peaks.Length.ShouldBe(1000);
        peaks.ShouldAllBe(p => p == 0f);
    }

    [Fact]
    public void CalculatePeaks_EmptyBytes_ReturnsZeroArray()
    {
        var peaks = WaveformCalculator.CalculatePeaks(Array.Empty<byte>(), peakCount: 10);

        peaks.Length.ShouldBe(10);
        peaks.ShouldAllBe(p => p == 0f);
    }

    // ── Correctness ───────────────────────────────────────────────────────────

    [Fact]
    public void CalculatePeaks_UniformPositiveSamples_AllPeaksEqualValue()
    {
        // 4000 samples all at 0.5 → every chunk max is 0.5
        var samples = Enumerable.Repeat(0.5f, 4000).ToArray();

        var peaks = WaveformCalculator.CalculatePeaks(samples, peakCount: 10);

        peaks.Length.ShouldBe(10);
        peaks.ShouldAllBe(p => Math.Abs(p - 0.5f) < 1e-5f);
    }

    [Fact]
    public void CalculatePeaks_NegativeSamples_UsesAbsoluteValue()
    {
        var samples = Enumerable.Repeat(-0.7f, 4000).ToArray();

        var peaks = WaveformCalculator.CalculatePeaks(samples, peakCount: 10);

        peaks.ShouldAllBe(p => Math.Abs(p - 0.7f) < 1e-5f);
    }

    [Fact]
    public void CalculatePeaks_SamplesAbove1_ClampedTo1()
    {
        var samples = new float[] { 1.5f, 2.0f, -3.0f };

        var peaks = WaveformCalculator.CalculatePeaks(samples, peakCount: 1);

        peaks[0].ShouldBe(1f);
    }

    [Fact]
    public void CalculatePeaks_SingleSample_CorrectPeak()
    {
        var peaks = WaveformCalculator.CalculatePeaks(new float[] { 0.42f }, peakCount: 5);

        // First chunk contains the sample.
        peaks[0].ShouldBe(0.42f, tolerance: 1e-5);
    }

    [Fact]
    public void CalculatePeaks_ReturnsExactPeakCount()
    {
        var samples = Enumerable.Range(0, 10_000).Select(i => (float)i / 10_000).ToArray();

        var peaks = WaveformCalculator.CalculatePeaks(samples, peakCount: 1000);

        peaks.Length.ShouldBe(1000);
    }

    [Fact]
    public void CalculatePeaks_AllValuesInRange0To1()
    {
        var rng = new Random(42);
        var samples = Enumerable.Range(0, 50_000).Select(_ => (float)(rng.NextDouble() * 2 - 1)).ToArray();

        var peaks = WaveformCalculator.CalculatePeaks(samples, peakCount: 1000);

        peaks.ShouldAllBe(p => p >= 0f && p <= 1f);
    }

    // ── Byte overload ─────────────────────────────────────────────────────────

    [Fact]
    public void CalculatePeaks_FromBytes_MatchesFloatOverload()
    {
        var samples = new float[] { 0.1f, 0.5f, 0.9f, 0.3f };
        var bytes = new byte[samples.Length * 4];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);

        var fromSamples = WaveformCalculator.CalculatePeaks(samples, peakCount: 2);
        var fromBytes = WaveformCalculator.CalculatePeaks(bytes, peakCount: 2);

        fromBytes.Length.ShouldBe(fromSamples.Length);
        for (var i = 0; i < fromSamples.Length; i++)
            fromBytes[i].ShouldBe(fromSamples[i], tolerance: 1e-6);
    }
}
