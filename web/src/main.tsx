import { StrictMode, Suspense } from "react";
import { createRoot } from "react-dom/client";
import { ThemeProvider } from "@/components/theme-provider";
import { QueryProvider } from "@/app/providers/query-provider";
import { AppRouter } from "@/app/router";
import "./index.css";

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <ThemeProvider>
      <QueryProvider>
        <Suspense>
          <AppRouter />
        </Suspense>
      </QueryProvider>
    </ThemeProvider>
  </StrictMode>,
);
