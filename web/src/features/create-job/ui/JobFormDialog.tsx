import { useState } from "react";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useCreateJob } from "@/entities/job";
import type { NormalizeParams, TranscodeParams } from "@/entities/job";
import { TranscodeForm } from "./TranscodeForm";
import { NormalizeForm } from "./NormalizeForm";

interface JobFormDialogProps {
  fileId: string;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  defaultTab?: "TRANSCODE" | "NORMALIZE";
}

export function JobFormDialog({ fileId, open, onOpenChange, defaultTab = "TRANSCODE" }: JobFormDialogProps) {
  const [tab, setTab] = useState<"TRANSCODE" | "NORMALIZE">(defaultTab);
  const { mutateAsync, isPending } = useCreateJob(fileId);

  async function handleTranscode(params: TranscodeParams) {
    await mutateAsync({ type: "TRANSCODE", params });
    onOpenChange(false);
  }

  async function handleNormalize(params: NormalizeParams) {
    await mutateAsync({ type: "NORMALIZE", params });
    onOpenChange(false);
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-sm">
        <DialogHeader>
          <DialogTitle>Create job</DialogTitle>
        </DialogHeader>
        <Tabs value={tab} onValueChange={(v) => setTab(v as "TRANSCODE" | "NORMALIZE")}>
          <TabsList className="w-full">
            <TabsTrigger value="TRANSCODE" className="flex-1">Transcode</TabsTrigger>
            <TabsTrigger value="NORMALIZE" className="flex-1">Normalize</TabsTrigger>
          </TabsList>
          <TabsContent value="TRANSCODE" className="pt-3">
            <TranscodeForm onSubmit={(p) => void handleTranscode(p)} loading={isPending} />
          </TabsContent>
          <TabsContent value="NORMALIZE" className="pt-3">
            <NormalizeForm onSubmit={(p) => void handleNormalize(p)} loading={isPending} />
          </TabsContent>
        </Tabs>
      </DialogContent>
    </Dialog>
  );
}
