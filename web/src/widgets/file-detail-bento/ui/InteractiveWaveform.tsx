import { useEffect, useRef, useState, useCallback } from "react";
import { RiPlayFill, RiPauseFill, RiStopFill } from "@remixicon/react";
import { Button } from "@/components/ui/button";
import { apiFetch } from "@/shared/api/client";

interface InteractiveWaveformProps {
  peaks: number[];
  fileId: string;
  className?: string;
}

type PlayState = "stopped" | "playing" | "paused";

function formatTime(secs: number): string {
  const m = Math.floor(secs / 60);
  const s = Math.floor(secs % 60);
  return `${m}:${s.toString().padStart(2, "0")}`;
}

function destroyAudio(audio: HTMLAudioElement | null) {
  if (!audio) return;
  audio.pause();
  audio.currentTime = 0;
}

export function InteractiveWaveform({ peaks, fileId, className }: InteractiveWaveformProps) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const audioRef = useRef<HTMLAudioElement | null>(null);
  const audioCleanupRef = useRef<(() => void) | null>(null);
  const rafRef = useRef<number>(0);
  const [playState, setPlayState] = useState<PlayState>("stopped");
  const [currentTime, setCurrentTime] = useState(0);
  const [duration, setDuration] = useState(0);

  const drawWaveform = useCallback(
    (progress: number) => {
      const canvas = canvasRef.current;
      if (!canvas || peaks.length === 0) return;

      const ctx = canvas.getContext("2d");
      if (!ctx) return;

      const dpr = window.devicePixelRatio || 1;
      const cssW = canvas.clientWidth;
      const cssH = canvas.clientHeight;
      if (cssW === 0 || cssH === 0) return;

      const physW = Math.round(cssW * dpr);
      const physH = Math.round(cssH * dpr);
      if (canvas.width !== physW || canvas.height !== physH) {
        canvas.width = physW;
        canvas.height = physH;
      }

      const style = getComputedStyle(document.documentElement);
      const chart1 = style.getPropertyValue("--chart-1").trim();
      const chart2 = style.getPropertyValue("--chart-2").trim();

      const { width, height } = canvas;
      ctx.clearRect(0, 0, width, height);

      const barWidth = width / peaks.length;
      const mid = height / 2;
      const maxPeak = Math.max(...peaks, 0.001);
      const idle = progress === 0;
      const playedX = progress * width;

      peaks.forEach((peak, i) => {
        const normalized = peak / maxPeak;
        const barHeight = Math.max(1, normalized * mid);
        const x = i * barWidth;
        const isPlayed = idle || x < playedX;

        ctx.globalAlpha = isPlayed ? 1 : 0.3;
        ctx.fillStyle = isPlayed ? chart1 : chart2;
        ctx.fillRect(x, mid - barHeight, Math.max(1, barWidth - 0.5), barHeight);

        ctx.globalAlpha = isPlayed ? 0.33 : 0.1;
        ctx.fillRect(x, mid, Math.max(1, barWidth - 0.5), barHeight);
      });

      // playhead line
      if (progress > 0 && progress < 1) {
        ctx.globalAlpha = 0.9;
        ctx.fillStyle = chart1;
        ctx.fillRect(playedX - 1, 0, 2, height);
      }

      ctx.globalAlpha = 1;
    },
    [peaks],
  );

  // initial draw + redraw when theme class changes on <html>
  useEffect(() => {
    const redraw = () => {
      const audio = audioRef.current;
      const progress = audio && audio.duration > 0 ? audio.currentTime / audio.duration : 0;
      drawWaveform(progress);
    };

    redraw();

    const observer = new MutationObserver(redraw);
    observer.observe(document.documentElement, { attributes: true, attributeFilter: ["class"] });

    return () => observer.disconnect();
  }, [drawWaveform]);

  const startRaf = useCallback(() => {
    const tick = () => {
      const audio = audioRef.current;
      if (!audio) return;
      const progress = audio.duration > 0 ? audio.currentTime / audio.duration : 0;
      drawWaveform(progress);
      setCurrentTime(audio.currentTime);
      rafRef.current = requestAnimationFrame(tick);
    };
    rafRef.current = requestAnimationFrame(tick);
  }, [drawWaveform]);

  const stopRaf = useCallback(() => {
    cancelAnimationFrame(rafRef.current);
  }, []);

  const getAudioUrl = useCallback(
    () => apiFetch<{ url: string }>(`/files/${fileId}/original`).then((r) => r.url),
    [fileId],
  );

  const handlePlay = useCallback(async () => {
    if (playState === "paused" && audioRef.current) {
      void audioRef.current.play();
      setPlayState("playing");
      startRaf();
      return;
    }

    if (playState === "playing") {
      audioRef.current?.pause();
      stopRaf();
      setPlayState("paused");
      return;
    }

    // stopped → start fresh
    audioCleanupRef.current?.();
    destroyAudio(audioRef.current);

    const url = await getAudioUrl();
    const audio = new Audio(url);

    const onMetadata = () => setDuration(audio.duration);
    const onEnded = () => {
      stopRaf();
      setPlayState("stopped");
      setCurrentTime(0);
      drawWaveform(0);
    };

    audio.addEventListener("loadedmetadata", onMetadata);
    audio.addEventListener("ended", onEnded);
    audioCleanupRef.current = () => {
      audio.removeEventListener("loadedmetadata", onMetadata);
      audio.removeEventListener("ended", onEnded);
    };

    audioRef.current = audio;
    audio.play().catch(() => {});
    setPlayState("playing");
    startRaf();
  }, [playState, getAudioUrl, startRaf, stopRaf, drawWaveform]);

  const handleStop = useCallback(() => {
    if (!audioRef.current) return;
    audioRef.current.pause();
    audioRef.current.currentTime = 0;
    stopRaf();
    setPlayState("stopped");
    setCurrentTime(0);
    drawWaveform(0);
  }, [stopRaf, drawWaveform]);

  const handleCanvasClick = useCallback(
    (e: React.MouseEvent<HTMLCanvasElement>) => {
      const audio = audioRef.current;
      if (!audio || playState === "stopped") return;
      const rect = e.currentTarget.getBoundingClientRect();
      const progress = (e.clientX - rect.left) / rect.width;
      audio.currentTime = progress * audio.duration;
    },
    [playState],
  );

  useEffect(() => {
    return () => {
      stopRaf();
      audioCleanupRef.current?.();
      destroyAudio(audioRef.current);
      audioRef.current = null;
    };
  }, [stopRaf]);

  return (
    <div className={className}>
      <canvas
        ref={canvasRef}
        className={`w-full h-[72px] ${playState !== "stopped" ? "cursor-pointer" : ""}`}
        onClick={handleCanvasClick}
      />
      <div className="flex items-center gap-2 mt-2.5">
        <Button
          size="sm"
          variant="outline"
          className="h-7 px-2.5 gap-1.5"
          onClick={() => void handlePlay()}
        >
          {playState === "playing" ? <RiPauseFill size={14} /> : <RiPlayFill size={14} />}
          <span className="text-xs">{playState === "playing" ? "Pause" : "Play"}</span>
        </Button>
        <Button
          size="sm"
          variant="outline"
          className="h-7 px-2.5 gap-1.5"
          disabled={playState === "stopped"}
          onClick={handleStop}
        >
          <RiStopFill size={14} />
          <span className="text-xs">Stop</span>
        </Button>
        {duration > 0 && (
          <span className="text-xs text-muted-foreground tabular-nums ml-1">
            {formatTime(currentTime)} / {formatTime(duration)}
          </span>
        )}
      </div>
    </div>
  );
}
