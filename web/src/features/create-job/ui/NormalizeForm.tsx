import { useState } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Slider } from "@/components/ui/slider";
import type { NormalizeParams } from "@/entities/job";

interface NormalizeFormProps {
  onSubmit: (params: NormalizeParams) => void;
  loading?: boolean;
}

export function NormalizeForm({ onSubmit, loading }: NormalizeFormProps) {
  const [targetLufs, setTargetLufs] = useState(-14);
  const [truePeak, setTruePeak] = useState(-1);

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    onSubmit({ targetLufs, truePeak });
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-4">
      <div className="flex flex-col gap-2">
        <div className="flex items-center justify-between">
          <Label>Target loudness</Label>
          <span className="text-[11px] text-muted-foreground">{targetLufs} LUFS</span>
        </div>
        <Slider
          min={-70}
          max={-5}
          step={0.5}
          value={[targetLufs]}
          onValueChange={([v]) => setTargetLufs(v ?? targetLufs)}
        />
      </div>
      <div className="flex flex-col gap-1.5">
        <div className="flex items-center justify-between">
          <Label htmlFor="truePeak">True peak (dBTP)</Label>
          <span className="text-[11px] text-muted-foreground">{truePeak} dBTP</span>
        </div>
        <Input
          id="truePeak"
          type="number"
          min={-9}
          max={0}
          step={0.1}
          value={truePeak}
          onChange={(e) => setTruePeak(Number(e.target.value))}
        />
      </div>
      <Button type="submit" disabled={loading}>
        {loading ? "Creating…" : "Create job"}
      </Button>
    </form>
  );
}
