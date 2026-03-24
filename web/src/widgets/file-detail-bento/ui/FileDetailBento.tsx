import { useMemo } from "react";
import { Skeleton } from "@/components/ui/skeleton";
import { formatBytes } from "@/shared/lib/format-bytes";
import { formatDuration } from "@/shared/lib/format-duration";
import { formatLufs } from "@/shared/lib/format-lufs";
import { StatusBadge } from "@/shared/ui/StatusBadge";
import { DeleteFileButton } from "@/features/delete-file";
import type { AudioFileDetail } from "@/entities/file";
import { useSpectrogramUrl } from "@/entities/file";
import { InteractiveWaveform } from "./InteractiveWaveform";
import { AudioMetrics } from "./AudioMetrics";
import { SpectrogramCard } from "./SpectrogramCard";
import { QuickActionsCard } from "./QuickActionsCard";
import { JobsHistory } from "./JobsHistory";
import { CodecInfoCard } from "./CodecInfoCard";

interface FileDetailBentoProps {
  file: AudioFileDetail;
}

export function FileDetailBento({ file }: FileDetailBentoProps) {
  const jobs = useMemo(
    () =>
      [...(file.jobs ?? [])].sort(
        (a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime(),
      ),
    [file.jobs],
  );

  const peaks = file.peaks ? (JSON.parse(file.peaks) as number[]) : null;

  const { data: spectrogramUrl = null } = useSpectrogramUrl(file.id, file.spectrogramDone);

  return (
    <div className="grid grid-cols-12 gap-2.5 p-5">
      {/* Row 1: waveform + file info */}
      <div className="col-span-8 bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
        <p className="text-[11px] text-muted-foreground tracking-wide mb-2.5">Waveform</p>
        {peaks && peaks.length > 0 ? (
          <InteractiveWaveform peaks={peaks} fileId={file.id} />
        ) : (
          <Skeleton className="h-[72px] w-full rounded-lg" />
        )}
      </div>
      <div className="col-span-4 bg-card border border-border/40 rounded-xl p-4 overflow-hidden flex flex-col gap-3">
        <div>
          <p className="text-[11px] text-muted-foreground tracking-wide mb-1">Filename</p>
          <p className="text-[13px] font-medium text-foreground truncate">{file.originalFilename}</p>
        </div>
        <div className="grid grid-cols-2 gap-3">
          <div>
            <p className="text-[11px] text-muted-foreground">Duration</p>
            <p className="text-[13px] font-medium text-foreground">
              {file.durationSec != null ? formatDuration(file.durationSec) : "—"}
            </p>
          </div>
          <div>
            <p className="text-[11px] text-muted-foreground">Size</p>
            <p className="text-[13px] font-medium text-foreground">
              {file.fileSizeBytes != null ? formatBytes(file.fileSizeBytes) : "—"}
            </p>
          </div>
        </div>
        <div className="flex items-center justify-between">
          <StatusBadge status={file.status} />
          <DeleteFileButton fileId={file.id} redirect />
        </div>
      </div>

      {/* Row 2: loudness metrics */}
      <div className="col-span-3 bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
        <p className="text-[11px] text-muted-foreground tracking-wide mb-1">Loudness</p>
        <p className="text-2xl font-medium text-foreground leading-none">
          {file.loudnessLufs != null ? formatLufs(file.loudnessLufs) : "—"}
        </p>
      </div>
      <div className="col-span-3 bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
        <p className="text-[11px] text-muted-foreground tracking-wide mb-1">True peak</p>
        <p className="text-2xl font-medium text-foreground leading-none">
          {file.truePeakDb != null ? `${file.truePeakDb.toFixed(1)} dBTP` : "—"}
        </p>
      </div>
      <div className="col-span-3 bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
        <p className="text-[11px] text-muted-foreground tracking-wide mb-1">LRA</p>
        <p className="text-2xl font-medium text-foreground leading-none">
          {file.lra != null ? `${file.lra.toFixed(1)} LU` : "—"}
        </p>
      </div>
      <div className="col-span-3 bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
        <p className="text-[11px] text-muted-foreground tracking-wide mb-1">Sample rate</p>
        <p className="text-2xl font-medium text-foreground leading-none">
          {file.sampleRate != null ? `${file.sampleRate} Hz` : "—"}
        </p>
      </div>

      {/* Row 3: levels + spectrogram + quick actions */}
      <div className="col-span-4">
        <AudioMetrics
          meanVolumeDb={file.meanVolumeDb}
          maxVolumeDb={file.maxVolumeDb}
          lra={file.lra}
        />
      </div>
      <div className="col-span-4">
        <SpectrogramCard
          spectrogramUrl={spectrogramUrl}
          spectrogramDone={file.spectrogramDone}
        />
      </div>
      <div className="col-span-4">
        {file.status === "Ready" && <QuickActionsCard fileId={file.id} />}
      </div>

      {/* Row 4: jobs history + codec info */}
      <div className="col-span-5">
        <JobsHistory fileId={file.id} jobs={jobs} />
      </div>
      <div className="col-span-3">
        <CodecInfoCard file={file} />
      </div>
      <div className="col-span-4">
        {/* placeholder for additional content */}
      </div>
    </div>
  );
}
