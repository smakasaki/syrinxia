import { Link } from "react-router-dom";
import { LogoutButton, useAuthStore } from "@/features/auth";
import { ThemeToggle } from "@/features/theme";
import { ROUTES } from "@/shared/config/routes";

export function AppHeader() {
  const user = useAuthStore((s) => s.user);

  return (
    <header className="flex h-12 items-center justify-between border-b border-border/40 px-5">
      <Link to={ROUTES.HOME} className="flex items-center gap-2 text-[13px] font-medium tracking-tight text-foreground">
        <img src="/logo-160.svg" alt="Syrinxia" className="h-6 w-6" />
        Syrinxia
      </Link>
      <nav className="flex items-center gap-1">
        <ThemeToggle />
        {user && <LogoutButton />}
      </nav>
    </header>
  );
}
