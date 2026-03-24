import { Badge } from "@/components/ui/badge";
import type { FileStatus, JobStatus } from "@/shared/api/types";

type Status = FileStatus | JobStatus;

const statusConfig: Record<Status, { label: string; className: string }> = {
  Ready: {
    label: "Ready",
    className:
      "text-green-600 border-green-200 bg-green-50 dark:bg-green-950 dark:border-green-800 dark:text-green-400",
  },
  Completed: {
    label: "Completed",
    className:
      "text-green-600 border-green-200 bg-green-50 dark:bg-green-950 dark:border-green-800 dark:text-green-400",
  },
  Analyzing: {
    label: "Analyzing",
    className:
      "text-amber-600 border-amber-200 bg-amber-50 dark:bg-amber-950 dark:border-amber-800 dark:text-amber-400",
  },
  InProgress: {
    label: "In progress",
    className:
      "text-amber-600 border-amber-200 bg-amber-50 dark:bg-amber-950 dark:border-amber-800 dark:text-amber-400",
  },
  Uploading: {
    label: "Uploading",
    className:
      "text-amber-600 border-amber-200 bg-amber-50 dark:bg-amber-950 dark:border-amber-800 dark:text-amber-400",
  },
  Failed: {
    label: "Failed",
    className:
      "text-red-600 border-red-200 bg-red-50 dark:bg-red-950 dark:border-red-800 dark:text-red-400",
  },
  Pending: {
    label: "Pending",
    className: "",
  },
  Cancelled: {
    label: "Cancelled",
    className: "text-muted-foreground",
  },
};

interface StatusBadgeProps {
  status: Status;
  className?: string;
}

export function StatusBadge({ status, className }: StatusBadgeProps) {
  const config = statusConfig[status] ?? { label: status ?? "Unknown", className: "text-muted-foreground" };
  return (
    <Badge variant="outline" className={`${config.className} ${className ?? ""}`}>
      {config.label}
    </Badge>
  );
}
