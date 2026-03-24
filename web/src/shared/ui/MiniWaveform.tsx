import { useEffect, useRef } from "react";

interface MiniWaveformProps {
  peaks: number[];
  className?: string;
}

export function MiniWaveform({ peaks, className }: MiniWaveformProps) {
  const canvasRef = useRef<HTMLCanvasElement>(null);

  useEffect(() => {
    const canvas = canvasRef.current;

    const draw = () => {
      if (!canvas || peaks.length === 0) return;
      const ctx = canvas.getContext("2d");
      if (!ctx) return;

      const dpr = window.devicePixelRatio || 1;
      const cssW = canvas.clientWidth || 80;
      const cssH = canvas.clientHeight || 28;
      const physW = Math.round(cssW * dpr);
      const physH = Math.round(cssH * dpr);
      if (canvas.width !== physW || canvas.height !== physH) {
        canvas.width = physW;
        canvas.height = physH;
      }

      const color = getComputedStyle(document.documentElement)
        .getPropertyValue("--chart-1")
        .trim();

      const { width, height } = canvas;
      ctx.clearRect(0, 0, width, height);

      const barWidth = width / peaks.length;
      const mid = height / 2;
      const maxPeak = Math.max(...peaks, 0.001);

      ctx.fillStyle = color;

      peaks.forEach((peak, i) => {
        const normalized = peak / maxPeak;
        const barHeight = Math.max(1, normalized * mid);
        const x = i * barWidth;
        ctx.fillRect(x, mid - barHeight, Math.max(1, barWidth - 0.5), barHeight * 2);
      });
    };

    draw();

    const observer = new MutationObserver(draw);
    observer.observe(document.documentElement, { attributes: true, attributeFilter: ["class"] });

    return () => observer.disconnect();
  }, [peaks]);

  return (
    <canvas
      ref={canvasRef}
      width={80}
      height={28}
      className={className}
    />
  );
}
