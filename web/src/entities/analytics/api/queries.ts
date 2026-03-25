import { useGetAnalytics } from "@/shared/api/generated";
import type { AnalyticsSnapshot } from "@/shared/api/types";

export function useAnalytics(enabled = true) {
  return useGetAnalytics({
    query: {
      enabled,
      refetchInterval: enabled ? 10000 : false,
      select: (res) => (res.status === 200 ? (res.data as unknown as AnalyticsSnapshot) : null),
    },
  });
}
