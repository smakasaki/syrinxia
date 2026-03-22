using System.Globalization;
using System.Text.RegularExpressions;
using Syrinxia.Workers.Domain;

namespace Syrinxia.Workers.Services;

public static partial class FfmpegOutputParser
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    [GeneratedRegex(@"I:\s*([-\d.]+)\s*LUFS")]
    private static partial Regex LufsRegex();

    [GeneratedRegex(@"True peak:.*?Peak:\s*([-\d.]+)\s*dBFS",
        RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex TruePeakRegex();

    [GeneratedRegex(@"LRA:\s*([\d.]+)\s*LU\b")]
    private static partial Regex LraRegex();

    [GeneratedRegex(@"mean_volume:\s*([-\d.]+)\s*dB")]
    private static partial Regex MeanVolumeRegex();

    [GeneratedRegex(@"max_volume:\s*([-\d.]+)\s*dB")]
    private static partial Regex MaxVolumeRegex();

    public static void ParseLoudness(string output, AudioFile file)
    {
        var lufsMatches = LufsRegex().Matches(output);
        if (lufsMatches.Count > 0 &&
            double.TryParse(lufsMatches[^1].Groups[1].Value, NumberStyles.Any, Inv, out var lufs))
            file.LoudnessLufs = lufs;

        var peakMatch = TruePeakRegex().Match(output);
        if (peakMatch.Success &&
            double.TryParse(peakMatch.Groups[1].Value, NumberStyles.Any, Inv, out var peak))
            file.TruePeakDb = peak;

        var lraMatches = LraRegex().Matches(output);
        if (lraMatches.Count > 0 &&
            double.TryParse(lraMatches[^1].Groups[1].Value, NumberStyles.Any, Inv, out var lra))
            file.Lra = lra;
    }

    public static void ParseVolume(string output, AudioFile file)
    {
        var meanMatch = MeanVolumeRegex().Match(output);
        if (meanMatch.Success &&
            double.TryParse(meanMatch.Groups[1].Value, NumberStyles.Any, Inv, out var mean))
            file.MeanVolumeDb = mean;

        var maxMatch = MaxVolumeRegex().Match(output);
        if (maxMatch.Success &&
            double.TryParse(maxMatch.Groups[1].Value, NumberStyles.Any, Inv, out var max))
            file.MaxVolumeDb = max;
    }
}
