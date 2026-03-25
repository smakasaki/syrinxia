import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
  cancelJob,
  createJob,
  getGetFileQueryKey,
  getListJobsQueryKey,
} from "@/shared/api/generated";
import type { CreateJobBody } from "@/shared/api/types";

export function useCreateJob(fileId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: CreateJobBody) =>
      createJob(fileId, { type: body.type, params: body.params }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: getListJobsQueryKey(fileId) });
      void queryClient.invalidateQueries({ queryKey: getGetFileQueryKey(fileId) });
    },
  });
}

export function useCancelJob(fileId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (jobId: string) => cancelJob(jobId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: getListJobsQueryKey(fileId) });
      void queryClient.invalidateQueries({ queryKey: getGetFileQueryKey(fileId) });
    },
  });
}
