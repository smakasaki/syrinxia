import { useMemo, useState } from "react";
import { useDebounce } from "@/shared/lib/use-debounce";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { useFiles, useUserStats } from "@/entities/file";
import { useAnalytics } from "@/entities/analytics";
import { useAuthStore } from "@/features/auth";
import { UploadZone } from "@/features/upload-file";
import { EmptyState } from "@/shared/ui/EmptyState";
import { StatCard } from "./StatCard";
import { FileRow } from "./FileRow";
import { CodecChart } from "./CodecChart";
import { ProcessingTimes } from "./ProcessingTimes";
import { RecentJobs } from "./RecentJobs";
import type { FileStatus } from "@/entities/file";

const PAGE_SIZE = 20;

export function FileListBento() {
  const [status, setStatus] = useState<FileStatus | "ALL">("ALL");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);

  const debouncedSearch = useDebounce(search, 400);
  const [prevDebouncedSearch, setPrevDebouncedSearch] = useState(debouncedSearch);
  if (prevDebouncedSearch !== debouncedSearch) {
    setPrevDebouncedSearch(debouncedSearch);
    setPage(1);
  }

  const isAdmin = useAuthStore((s) => s.user?.role === "Admin");

  const { data: filesData, isLoading: filesLoading } = useFiles({
    status: status === "ALL" ? undefined : status,
    search: debouncedSearch || undefined,
    page,
    pageSize: PAGE_SIZE,
  });

  const { data: analytics } = useAnalytics(isAdmin);
  const { data: userStats } = useUserStats(!isAdmin);

  const files = (filesData?.items ?? []) as Parameters<typeof FileRow>[0]["file"][];
  const totalPages = filesData?.totalPages ?? 1;

  const jobsByCodec = useMemo<Record<string, number>>(() => {
    if (!analytics?.jobsByCodec) return {};
    try {
      return JSON.parse(analytics.jobsByCodec) as Record<string, number>;
    } catch {
      return {};
    }
  }, [analytics]);

  return (
    <div className="grid grid-cols-12 gap-2.5 p-5">
      {/* Row 1 — stat cards */}
      <div className="col-span-4">
        <UploadZone />
      </div>

      {isAdmin ? (
        <>
          <div className="col-span-2">
            <StatCard label="Total files" value={analytics?.totalFiles ?? "—"} />
          </div>
          <div className="col-span-2">
            <StatCard label="Ready" value={analytics?.readyFiles ?? "—"} sub="files processed" />
          </div>
          <div className="col-span-2">
            <StatCard label="Jobs run" value={analytics?.totalJobs ?? "—"} />
          </div>
          <div className="col-span-2">
            <StatCard label="Failed jobs" value={analytics?.failedJobs ?? "—"} />
          </div>
        </>
      ) : (
        <>
          <div className="col-span-2">
            <StatCard label="My files" value={userStats?.total ?? "—"} />
          </div>
          <div className="col-span-2">
            <StatCard label="Ready" value={userStats?.ready ?? "—"} sub="files processed" />
          </div>
          <div className="col-span-2">
            <StatCard label="Processing" value={userStats?.processing ?? "—"} sub="in queue" />
          </div>
          <div className="col-span-2">
            <StatCard label="Failed" value={userStats?.failed ?? "—"} />
          </div>
        </>
      )}

      {/* Row 2 — file list + sidebar */}
      <div className="col-span-8 bg-card border border-border/40 rounded-xl overflow-hidden">
        <div className="flex items-center gap-2 px-4 pt-4 pb-3 border-b border-border/40">
          <p className="text-[11px] text-muted-foreground tracking-wide flex-1">Files</p>
          <Input
            placeholder="Search…"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            className="h-7 w-36 text-[11px]"
          />
          <Select
            value={status}
            onValueChange={(v) => {
              setStatus(v as FileStatus | "ALL");
              setPage(1);
            }}
          >
            <SelectTrigger className="h-7 w-28 text-[11px]">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="ALL">All</SelectItem>
              <SelectItem value="Ready">Ready</SelectItem>
              <SelectItem value="Analyzing">Analyzing</SelectItem>
              <SelectItem value="Uploading">Uploading</SelectItem>
              <SelectItem value="Failed">Failed</SelectItem>
            </SelectContent>
          </Select>
        </div>

        <div className="p-2">
          {filesLoading ? (
            <div className="flex flex-col gap-1 p-2">
              {Array.from({ length: 5 }).map((_, i) => (
                <Skeleton key={i} className="h-10 w-full rounded-lg" />
              ))}
            </div>
          ) : files.length === 0 ? (
            <EmptyState title="No files" description="Upload an audio file to get started" />
          ) : (
            <>
              {files.map((file) => (
                <FileRow key={file.id} file={file} />
              ))}
              {totalPages > 1 && (
                <div className="flex items-center justify-center gap-2 py-2">
                  <Button
                    size="sm"
                    variant="outline"
                    disabled={page === 1}
                    onClick={() => setPage((p) => p - 1)}
                    className="h-7 text-[11px]"
                  >
                    Previous
                  </Button>
                  <span className="text-[11px] text-muted-foreground">
                    {page} / {totalPages}
                  </span>
                  <Button
                    size="sm"
                    variant="outline"
                    disabled={page >= totalPages}
                    onClick={() => setPage((p) => p + 1)}
                    className="h-7 text-[11px]"
                  >
                    Next
                  </Button>
                </div>
              )}
            </>
          )}
        </div>
      </div>

      <div className="col-span-4 flex flex-col gap-2.5">
        {isAdmin && (
          <>
            <CodecChart jobsByCodec={jobsByCodec} />
            <ProcessingTimes
              avgWaveformMs={analytics?.avgWaveformDurationMs ?? 0}
              avgAnalysisMs={analytics?.avgAnalysisDurationMs ?? 0}
              avgSpectrogramMs={analytics?.avgSpectrogramDurationMs ?? 0}
              avgTranscodeMs={analytics?.avgTranscodeDurationMs ?? 0}
            />
          </>
        )}
        <RecentJobs />
      </div>
    </div>
  );
}
