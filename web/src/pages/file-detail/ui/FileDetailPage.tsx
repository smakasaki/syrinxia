import { useParams } from "react-router-dom";
import { Skeleton } from "@/components/ui/skeleton";
import { AppHeader } from "@/widgets/app-header";
import { FileDetailBento } from "@/widgets/file-detail-bento";
import { useFile } from "@/entities/file";

export default function FileDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { data: file, isLoading } = useFile(id ?? "");

  return (
    <div className="min-h-svh bg-background">
      <AppHeader />
      <main>
        {isLoading ? (
          <div className="p-5 grid grid-cols-12 gap-2.5">
            <Skeleton className="col-span-8 h-40 rounded-xl" />
            <Skeleton className="col-span-4 h-40 rounded-xl" />
            <Skeleton className="col-span-12 h-20 rounded-xl" />
          </div>
        ) : file ? (
          <FileDetailBento file={file} />
        ) : (
          <div className="flex items-center justify-center p-20">
            <p className="text-[13px] text-muted-foreground">File not found</p>
          </div>
        )}
      </main>
    </div>
  );
}
