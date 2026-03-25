import { StatusBadge } from "@/shared/ui/StatusBadge";
import { DownloadButton } from "@/features/download-job-result";
import { useRecentJobs } from "@/entities/job";
import { Skeleton } from "@/components/ui/skeleton";

export function RecentJobs() {
  const { data: jobs, isLoading } = useRecentJobs(8);

  return (
    <div className="bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
      <p className="text-[11px] text-muted-foreground tracking-wide mb-2.5">Recent jobs</p>
      {isLoading ? (
        <div className="flex flex-col gap-2">
          {Array.from({ length: 3 }).map((_, i) => (
            <Skeleton key={i} className="h-9 w-full rounded-lg" />
          ))}
        </div>
      ) : !jobs || jobs.length === 0 ? (
        <p className="text-[11px] text-muted-foreground">No jobs yet</p>
      ) : (
        <div className="flex flex-col gap-2">
          {jobs.map((job) => (
            <div key={job.id} className="flex items-center gap-2">
              <div className="flex-1 min-w-0">
                <p className="text-[11px] font-medium text-foreground truncate">
                  {job.originalFilename}
                </p>
                <p className="text-[11px] text-muted-foreground">{job.type}</p>
              </div>
              <StatusBadge status={job.status} />
              {job.status === "Completed" && <DownloadButton jobId={job.id} />}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
