interface ProcessingTimesProps {
  avgWaveformMs: number;
  avgAnalysisMs: number;
  avgSpectrogramMs: number;
  avgTranscodeMs: number;
}

function msLabel(ms: number): string {
  if (ms === 0) return "—";
  if (ms < 1000) return `${Math.round(ms)}ms`;
  return `${(ms / 1000).toFixed(1)}s`;
}

export function ProcessingTimes({
  avgWaveformMs,
  avgAnalysisMs,
  avgSpectrogramMs,
  avgTranscodeMs,
}: ProcessingTimesProps) {
  const stats = [
    { label: "Waveform", value: avgWaveformMs },
    { label: "Analysis", value: avgAnalysisMs },
    { label: "Spectrogram", value: avgSpectrogramMs },
    { label: "Transcode", value: avgTranscodeMs },
  ];

  return (
    <div className="bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
      <p className="text-[11px] text-muted-foreground tracking-wide mb-2.5">Processing times</p>
      <div className="grid grid-cols-2 gap-3">
        {stats.map(({ label, value }) => (
          <div key={label}>
            <p className="text-[11px] text-muted-foreground">{label}</p>
            <p className="text-[13px] font-medium text-foreground">{msLabel(value)}</p>
          </div>
        ))}
      </div>
    </div>
  );
}
