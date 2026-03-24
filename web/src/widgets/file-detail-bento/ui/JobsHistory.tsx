import { StatusBadge } from "@/shared/ui/StatusBadge";
import { DownloadButton } from "@/features/download-job-result";
import { useCancelJob } from "@/entities/job";
import { Button } from "@/components/ui/button";
import { timeAgo } from "@/shared/lib/time-ago";
import type { Job } from "@/entities/job";

interface JobsHistoryProps {
  fileId: string;
  jobs: Job[];
}

export function JobsHistory({ fileId, jobs }: JobsHistoryProps) {
  const { mutate: cancel } = useCancelJob(fileId);

  return (
    <div className="bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
      <p className="text-[11px] text-muted-foreground tracking-wide mb-2.5">Jobs</p>
      {jobs.length === 0 ? (
        <p className="text-[11px] text-muted-foreground">No jobs yet</p>
      ) : (
        <div className="flex flex-col gap-2">
          {jobs.map((job) => (
            <div key={job.id} className="flex items-center gap-2">
              <div className="flex-1 min-w-0">
                <p className="text-[11px] font-medium text-foreground">{job.type}</p>
                <p className="text-[11px] text-muted-foreground">{timeAgo(job.createdAt)}</p>
              </div>
              <StatusBadge status={job.status} />
              {job.status === "Completed" && (
                <DownloadButton jobId={job.id} />
              )}
              {(job.status === "Pending" || job.status === "InProgress") && (
                <Button
                  size="sm"
                  variant="ghost"
                  className="h-6 text-[11px] text-muted-foreground"
                  onClick={() => cancel(job.id)}
                >
                  Cancel
                </Button>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
