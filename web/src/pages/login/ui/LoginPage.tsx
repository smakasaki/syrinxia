import { Link } from "react-router-dom";
import { LoginForm } from "@/features/auth";
import { AppHeader } from "@/widgets/app-header";
import { ROUTES } from "@/shared/config/routes";

export default function LoginPage() {
  return (
    <div className="min-h-svh bg-background">
      <AppHeader />
      <div className="flex items-center justify-center p-4 pt-16">
        <div className="w-full max-w-sm bg-card border border-border/40 rounded-xl p-6">
          <h1 className="text-[15px] font-medium text-foreground mb-1">Sign in</h1>
          <p className="text-[11px] text-muted-foreground mb-5">Enter your credentials to continue</p>
          <LoginForm />
          <p className="text-[11px] text-muted-foreground mt-4 text-center">
            No account?{" "}
            <Link to={ROUTES.REGISTER} className="text-foreground underline underline-offset-2">
              Create one
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}
