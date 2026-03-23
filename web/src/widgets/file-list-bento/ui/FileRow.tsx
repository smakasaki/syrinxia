import { useNavigate } from "react-router-dom";
import { MiniWaveform } from "@/shared/ui/MiniWaveform";
import { StatusBadge } from "@/shared/ui/StatusBadge";
import { formatBytes } from "@/shared/lib/format-bytes";
import { formatDuration } from "@/shared/lib/format-duration";
import { timeAgo } from "@/shared/lib/time-ago";
import { ROUTES } from "@/shared/config/routes";
import type { AudioFile } from "@/entities/file";

interface FileRowProps {
  file: AudioFile;
}

export function FileRow({ file }: FileRowProps) {
  const navigate = useNavigate();

  const meta = [
    file.durationSec != null ? formatDuration(file.durationSec) : null,
    file.fileSizeBytes != null ? formatBytes(file.fileSizeBytes) : null,
    timeAgo(file.createdAt),
  ]
    .filter(Boolean)
    .join(" · ");

  return (
    <button
      onClick={() => void navigate(ROUTES.FILE(file.id))}
      className="flex w-full items-center gap-3 rounded-lg px-2 py-2 hover:bg-accent/50 transition-colors text-left"
    >
      <div className="shrink-0">
        <MiniWaveform peaks={file.peaks ?? []} />
      </div>
      <div className="flex-1 min-w-0">
        <p className="text-[13px] font-medium text-foreground truncate">{file.originalFilename}</p>
        <p className="text-[11px] text-muted-foreground">{meta}</p>
      </div>
      <StatusBadge status={file.status} />
    </button>
  );
}
