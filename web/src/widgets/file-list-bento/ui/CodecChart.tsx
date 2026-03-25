interface CodecChartProps {
  jobsByCodec: Record<string, unknown>;
}

export function CodecChart({ jobsByCodec }: CodecChartProps) {
  const entries = Object.entries(jobsByCodec)
    .map(([codec, count]) => ({ codec, count: Number(count) }))
    .filter((e) => e.count > 0)
    .sort((a, b) => b.count - a.count);

  const total = entries.reduce((s, e) => s + e.count, 0);

  return (
    <div className="bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
      <p className="text-[11px] text-muted-foreground tracking-wide mb-2.5">Codec breakdown</p>
      {entries.length === 0 ? (
        <p className="text-[11px] text-muted-foreground">No data</p>
      ) : (
        <div className="flex flex-col gap-2">
          {entries.map(({ codec, count }) => {
            const pct = total > 0 ? (count / total) * 100 : 0;
            return (
              <div key={codec} className="flex flex-col gap-1">
                <div className="flex justify-between items-center">
                  <span className="text-[11px] text-muted-foreground uppercase tracking-wide">
                    {codec}
                  </span>
                  <span className="text-[11px] font-medium text-foreground">{count}</span>
                </div>
                <div className="h-1.5 w-full rounded-full bg-muted overflow-hidden">
                  <div
                    className="h-full rounded-full bg-primary transition-all"
                    style={{ width: `${pct}%` }}
                  />
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
