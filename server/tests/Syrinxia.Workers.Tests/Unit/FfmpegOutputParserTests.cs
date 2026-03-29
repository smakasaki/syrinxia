using Shouldly;
using Syrinxia.Workers.Domain;
using Syrinxia.Workers.Services;

namespace Syrinxia.Workers.Tests.Unit;

public class FfmpegOutputParserTests
{
    // ── ParseLoudness ─────────────────────────────────────────────────────────

    private const string TypicalEbur128Output = """
        [Parsed_ebur128_0 @ 0x12345] Summary:

          Integrated loudness:
            I:         -14.3 LUFS
            Threshold: -24.3 LUFS

          Loudness range:
            LRA:          6.2 LU
            Threshold:   -34.3 LUFS
            LRA low:     -20.1 LUFS
            LRA high:    -13.9 LUFS

          True peak:
            Peak:          -1.5 dBFS
        """;

    [Fact]
    public void ParseLoudness_TypicalOutput_ExtractsIntegratedLoudness()
    {
        var file = new AudioFile();
        FfmpegOutputParser.ParseLoudness(TypicalEbur128Output, file);

        file.LoudnessLufs.ShouldNotBeNull();
        file.LoudnessLufs.Value.ShouldBe(-14.3, tolerance: 0.01);
    }

    [Fact]
    public void ParseLoudness_TypicalOutput_ExtractsTruePeak()
    {
        var file = new AudioFile();
        FfmpegOutputParser.ParseLoudness(TypicalEbur128Output, file);

        file.TruePeakDb.ShouldNotBeNull();
        file.TruePeakDb.Value.ShouldBe(-1.5, tolerance: 0.01);
    }

    [Fact]
    public void ParseLoudness_TypicalOutput_ExtractsLra()
    {
        var file = new AudioFile();
        FfmpegOutputParser.ParseLoudness(TypicalEbur128Output, file);

        file.Lra.ShouldNotBeNull();
        file.Lra.Value.ShouldBe(6.2, tolerance: 0.01);
    }

    [Fact]
    public void ParseLoudness_PerFrameLinesPresent_UsesSummaryLufs()
    {
        // Per-frame lines appear before the summary; parser must take the last I: match.
        var output = """
            [ebur128] I: -70.0 LUFS M: -80.0
            [ebur128] I: -65.0 LUFS M: -75.0
            Summary:
              Integrated loudness:
                I:         -14.3 LUFS
              True peak:
                Peak:          -2.0 dBFS
            """;

        var file = new AudioFile();
        FfmpegOutputParser.ParseLoudness(output, file);

        file.LoudnessLufs.ShouldNotBeNull();
        file.LoudnessLufs.Value.ShouldBe(-14.3, tolerance: 0.01);
    }

    [Fact]
    public void ParseLoudness_EmptyOutput_LeavesNullFields()
    {
        var file = new AudioFile();
        FfmpegOutputParser.ParseLoudness(string.Empty, file);

        file.LoudnessLufs.ShouldBeNull();
        file.TruePeakDb.ShouldBeNull();
        file.Lra.ShouldBeNull();
    }

    [Fact]
    public void ParseLoudness_LraHighLowLinesPresent_DoesNotConfuseLraValue()
    {
        // "LRA low:" and "LRA high:" must not be matched by the LRA regex (\bLU\b guard).
        var output = """
            LRA low:     -20.1 LUFS
            LRA high:    -13.9 LUFS
            LRA:          6.2 LU
            """;

        var file = new AudioFile();
        FfmpegOutputParser.ParseLoudness(output, file);

        file.Lra.ShouldNotBeNull();
        file.Lra.Value.ShouldBe(6.2, tolerance: 0.01);
    }

    // ── ParseVolume ───────────────────────────────────────────────────────────

    private const string TypicalVolumedetectOutput = """
        [Parsed_volumedetect_0 @ 0xabcdef] mean_volume: -14.7 dB
        [Parsed_volumedetect_0 @ 0xabcdef] max_volume: -3.2 dB
        """;

    [Fact]
    public void ParseVolume_TypicalOutput_ExtractsMeanVolume()
    {
        var file = new AudioFile();
        FfmpegOutputParser.ParseVolume(TypicalVolumedetectOutput, file);

        file.MeanVolumeDb.ShouldNotBeNull();
        file.MeanVolumeDb.Value.ShouldBe(-14.7, tolerance: 0.01);
    }

    [Fact]
    public void ParseVolume_TypicalOutput_ExtractsMaxVolume()
    {
        var file = new AudioFile();
        FfmpegOutputParser.ParseVolume(TypicalVolumedetectOutput, file);

        file.MaxVolumeDb.ShouldNotBeNull();
        file.MaxVolumeDb.Value.ShouldBe(-3.2, tolerance: 0.01);
    }

    [Fact]
    public void ParseVolume_EmptyOutput_LeavesNullFields()
    {
        var file = new AudioFile();
        FfmpegOutputParser.ParseVolume(string.Empty, file);

        file.MeanVolumeDb.ShouldBeNull();
        file.MaxVolumeDb.ShouldBeNull();
    }

    [Fact]
    public void ParseVolume_ZeroValues_ParsedCorrectly()
    {
        var output = "mean_volume: 0.0 dB\nmax_volume: 0.0 dB";
        var file = new AudioFile();
        FfmpegOutputParser.ParseVolume(output, file);

        file.MeanVolumeDb.ShouldNotBeNull();
        file.MeanVolumeDb.Value.ShouldBe(0.0, tolerance: 0.001);
        file.MaxVolumeDb.ShouldNotBeNull();
        file.MaxVolumeDb.Value.ShouldBe(0.0, tolerance: 0.001);
    }
}
