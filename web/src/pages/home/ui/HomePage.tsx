import { AppHeader } from "@/widgets/app-header";
import { FileListBento } from "@/widgets/file-list-bento";

export default function HomePage() {
  return (
    <div className="min-h-svh bg-background">
      <AppHeader />
      <main>
        <FileListBento />
      </main>
    </div>
  );
}