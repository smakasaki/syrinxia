import { useState } from "react";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { TranscodeParams } from "@/entities/job";

interface TranscodeFormProps {
  onSubmit: (params: TranscodeParams) => void;
  loading?: boolean;
}

const BITRATES = ["64k", "96k", "128k", "192k", "256k", "320k"];

export function TranscodeForm({ onSubmit, loading }: TranscodeFormProps) {
  const [format, setFormat] = useState<"mp3" | "ogg" | "wav">("mp3");
  const [bitrate, setBitrate] = useState("128k");

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    onSubmit({ format, bitrate });
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-4">
      <div className="flex flex-col gap-1.5">
        <Label>Format</Label>
        <Select value={format} onValueChange={(v) => setFormat(v as "mp3" | "ogg" | "wav")}>
          <SelectTrigger>
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="mp3">MP3</SelectItem>
            <SelectItem value="ogg">OGG</SelectItem>
            <SelectItem value="wav">WAV</SelectItem>
          </SelectContent>
        </Select>
      </div>
      <div className="flex flex-col gap-1.5">
        <Label>Bitrate</Label>
        <Select value={bitrate} onValueChange={setBitrate}>
          <SelectTrigger>
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {BITRATES.map((b) => (
              <SelectItem key={b} value={b}>
                {b}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>
      <Button type="submit" disabled={loading}>
        {loading ? "Creating…" : "Create job"}
      </Button>
    </form>
  );
}
