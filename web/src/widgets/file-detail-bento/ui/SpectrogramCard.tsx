import { Skeleton } from "@/components/ui/skeleton";

interface SpectrogramCardProps {
  spectrogramUrl: string | null;
  spectrogramDone: boolean;
}

export function SpectrogramCard({ spectrogramUrl, spectrogramDone }: SpectrogramCardProps) {
  return (
    <div className="bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
      <p className="text-[11px] text-muted-foreground tracking-wide mb-2.5">Spectrogram</p>
      {spectrogramDone && spectrogramUrl ? (
        <img
          src={spectrogramUrl}
          alt="Spectrogram"
          className="w-full rounded-lg object-cover"
        />
      ) : spectrogramDone ? (
        <p className="text-[11px] text-muted-foreground">Spectrogram ready</p>
      ) : (
        <Skeleton className="h-24 w-full rounded-lg" />
      )}
    </div>
  );
}
