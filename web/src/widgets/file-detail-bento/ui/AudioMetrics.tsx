interface AudioMetricsProps {
  meanVolumeDb: number | null;
  maxVolumeDb: number | null;
  lra: number | null;
}

function dbBar(value: number | null, min: number, max: number): number {
  if (value == null) return 0;
  return Math.max(0, Math.min(100, ((value - min) / (max - min)) * 100));
}

export function AudioMetrics({ meanVolumeDb, maxVolumeDb, lra }: AudioMetricsProps) {
  const bars = [
    { label: "Mean volume", value: meanVolumeDb, unit: "dB", min: -60, max: 0 },
    { label: "Max volume", value: maxVolumeDb, unit: "dB", min: -60, max: 0 },
    { label: "LRA", value: lra, unit: "LU", min: 0, max: 20 },
  ];

  return (
    <div className="bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
      <p className="text-[11px] text-muted-foreground tracking-wide mb-2.5">Audio levels</p>
      <div className="flex flex-col gap-3">
        {bars.map(({ label, value, unit, min, max }) => (
          <div key={label}>
            <div className="flex justify-between items-center mb-1">
              <span className="text-[11px] text-muted-foreground">{label}</span>
              <span className="text-[11px] font-medium text-foreground">
                {value != null ? `${value.toFixed(1)} ${unit}` : "—"}
              </span>
            </div>
            <div className="h-1.5 w-full rounded-full bg-muted overflow-hidden">
              <div
                className="h-full rounded-full bg-primary transition-all"
                style={{ width: `${dbBar(value, min, max)}%` }}
              />
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
