import { useQuery } from "@tanstack/react-query";
import { useGetJob, useListJobs } from "@/shared/api/generated";
import { apiFetch } from "@/shared/api/client";
import type { JobStatus } from "@/shared/api/types";

export interface RecentJob {
  id: string;
  fileId: string;
  type: string;
  status: JobStatus;
  outputS3Key: string | null;
  originalFilename: string;
  createdAt: string;
  updatedAt: string;
}

export function useRecentJobs(limit = 8) {
  return useQuery({
    queryKey: ["jobs", "recent", limit] as const,
    queryFn: () => apiFetch<RecentJob[]>(`/jobs/recent?limit=${limit}`),
    refetchInterval: (query) => {
      const jobs = query.state.data;
      if (!jobs) return false;
      const hasActive = jobs.some((j) => j.status === "Pending" || j.status === "InProgress");
      return hasActive ? 3000 : false;
    },
  });
}

export function useJobs(fileId: string) {
  return useListJobs(fileId, {
    query: {
      enabled: Boolean(fileId),
      refetchInterval: (query) => {
        const jobs = query.state.data?.data;
        if (!jobs) return false;
        const hasActive = jobs.some(
          (j) => j.status === "Pending" || j.status === "InProgress",
        );
        return hasActive ? 2000 : false;
      },
    },
  });
}

export function useJob(jobId: string) {
  return useGetJob(jobId, {
    query: { enabled: Boolean(jobId) },
  });
}
