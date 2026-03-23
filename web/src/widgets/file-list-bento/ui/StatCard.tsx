interface StatCardProps {
  label: string;
  value: string | number;
  sub?: string;
}

export function StatCard({ label, value, sub }: StatCardProps) {
  return (
    <div className="bg-card border border-border/40 rounded-xl p-4 overflow-hidden flex flex-col justify-between">
      <p className="text-[11px] text-muted-foreground tracking-wide mb-1">{label}</p>
      <div>
        <p className="text-2xl font-medium text-foreground leading-none">{value}</p>
        {sub && <p className="text-[11px] text-muted-foreground mt-1">{sub}</p>}
      </div>
    </div>
  );
}
