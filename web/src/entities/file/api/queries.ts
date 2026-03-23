import { useQuery } from "@tanstack/react-query";
import { useGetFile, useListFiles } from "@/shared/api/generated";
import type { ListFilesParams } from "@/shared/api/generated/model";
import type { AudioFileDetail, FilesListResponse } from "@/shared/api/types";
import { apiFetch } from "@/shared/api/client";

export interface UserStats {
  total: number;
  ready: number;
  processing: number;
  failed: number;
}

function useTotalByStatus(status: string | undefined, enabled: boolean) {
  return useListFiles(
    { page: 1, pageSize: 1, ...(status ? { status } : {}) },
    {
      query: {
        enabled,
        select: (res): number =>
          res.status === 200 ? (res.data as { total?: number }).total ?? 0 : 0,
      },
    },
  );
}

export function useUserStats(enabled = true): { data: UserStats | undefined; isLoading: boolean } {
  const total = useTotalByStatus(undefined, enabled);
  const ready = useTotalByStatus("Ready", enabled);
  const failed = useTotalByStatus("Failed", enabled);

  const isLoading = total.isLoading || ready.isLoading || failed.isLoading;

  if (isLoading) return { data: undefined, isLoading: true };

  const t = (total.data as unknown as number) ?? 0;
  const r = (ready.data as unknown as number) ?? 0;
  const f = (failed.data as unknown as number) ?? 0;

  return {
    data: { total: t, ready: r, processing: Math.max(0, t - r - f), failed: f },
    isLoading: false,
  };
}

export function useFiles(params: ListFilesParams & { search?: string }) {
  return useListFiles(params, {
    query: {
      select: (response) =>
        response.status === 200 ? (response.data as unknown as FilesListResponse) : undefined,
      refetchInterval: (query) => {
        const data = query.state.data as FilesListResponse | undefined;
        if (!data?.items) return false;
        const hasActive = data.items.some(
          (f) => f.status === "Uploading" || f.status === "Analyzing",
        );
        return hasActive ? 3000 : false;
      },
    },
  });
}

export function useFile(id: string) {
  return useGetFile(id, {
    query: {
      enabled: Boolean(id),
      select: (response) =>
        response.status === 200 ? (response.data as unknown as AudioFileDetail) : undefined,
      refetchInterval: (query) => {
        const file = query.state.data as AudioFileDetail | undefined;
        if (!file) return false;
        return file.status !== "Ready" && file.status !== "Failed" ? 2000 : false;
      },
    },
  });
}

export function useSpectrogramUrl(fileId: string, spectrogramDone: boolean) {
  return useQuery({
    queryKey: ["files", fileId, "spectrogram"] as const,
    queryFn: () => apiFetch<{ url: string }>(`/files/${fileId}/spectrogram`).then((r) => r.url),
    enabled: Boolean(fileId) && spectrogramDone,
    staleTime: 10 * 60 * 1000,
  });
}
