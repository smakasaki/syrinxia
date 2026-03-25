import { useState } from "react";
import { Button } from "@/components/ui/button";
import { downloadJobOutput } from "@/shared/api/generated";

interface DownloadButtonProps {
  jobId: string;
  className?: string;
}

export function DownloadButton({ jobId, className }: DownloadButtonProps) {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleDownload() {
    setLoading(true);
    setError(null);
    try {
      const res = await downloadJobOutput(jobId);
      const { url } = res.data as unknown as { url: string };

      const fileRes = await fetch(url);
      if (!fileRes.ok) throw new Error(`Download failed: ${fileRes.status}`);
      const blob = await fileRes.blob();
      const objectUrl = URL.createObjectURL(blob);

      const filename = url.split("?")[0].split("/").pop() ?? `output-${jobId}`;
      const a = document.createElement("a");
      a.href = objectUrl;
      a.download = filename;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(objectUrl);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Download failed");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="flex flex-col items-end gap-0.5">
      <Button
        size="sm"
        variant="outline"
        className={className}
        disabled={loading}
        onClick={() => void handleDownload()}
      >
        {loading ? "…" : "Download"}
      </Button>
      {error && <p className="text-[10px] text-destructive">{error}</p>}
    </div>
  );
}
