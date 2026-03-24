import type { AudioFileDetail } from "@/entities/file";

interface CodecInfoCardProps {
  file: AudioFileDetail;
}

export function CodecInfoCard({ file }: CodecInfoCardProps) {
  const rows = [
    { label: "Codec", value: file.codec },
    { label: "Sample rate", value: file.sampleRate ? `${file.sampleRate} Hz` : null },
    { label: "Channels", value: file.channels },
    { label: "Bitrate", value: file.bitrate ? `${file.bitrate} kbps` : null },
  ];

  return (
    <div className="bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
      <p className="text-[11px] text-muted-foreground tracking-wide mb-2.5">Codec info</p>
      <div className="flex flex-col gap-2">
        {rows.map(({ label, value }) => (
          <div key={label} className="flex justify-between items-center">
            <span className="text-[11px] text-muted-foreground">{label}</span>
            <span className="text-[11px] font-medium text-foreground">
              {value != null ? String(value) : "—"}
            </span>
          </div>
        ))}
      </div>
    </div>
  );
}
