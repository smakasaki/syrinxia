import { useState } from "react";
import { Button } from "@/components/ui/button";
import { JobFormDialog } from "@/features/create-job";
import type { JobType } from "@/entities/job";

interface QuickActionsCardProps {
  fileId: string;
}

export function QuickActionsCard({ fileId }: QuickActionsCardProps) {
  const [open, setOpen] = useState(false);
  const [defaultTab, setDefaultTab] = useState<JobType>("TRANSCODE");

  function openDialog(tab: JobType) {
    setDefaultTab(tab);
    setOpen(true);
  }

  return (
    <div className="bg-card border border-border/40 rounded-xl p-4 overflow-hidden">
      <p className="text-[11px] text-muted-foreground tracking-wide mb-2.5">Quick actions</p>
      <div className="flex flex-col gap-2">
        <Button
          variant="outline"
          size="sm"
          className="w-full justify-start text-[13px]"
          onClick={() => openDialog("TRANSCODE")}
        >
          Transcode
        </Button>
        <Button
          variant="outline"
          size="sm"
          className="w-full justify-start text-[13px]"
          onClick={() => openDialog("NORMALIZE")}
        >
          Normalize loudness
        </Button>
      </div>
      <JobFormDialog
        fileId={fileId}
        open={open}
        onOpenChange={setOpen}
        defaultTab={defaultTab}
      />
    </div>
  );
}
