import { Link } from "react-router-dom";
import { RegisterForm } from "@/features/auth";
import { AppHeader } from "@/widgets/app-header";
import { ROUTES } from "@/shared/config/routes";

export default function RegisterPage() {
  return (
    <div className="min-h-svh bg-background">
      <AppHeader />
      <div className="flex items-center justify-center p-4 pt-16">
        <div className="w-full max-w-sm bg-card border border-border/40 rounded-xl p-6">
          <h1 className="text-[15px] font-medium text-foreground mb-1">Create account</h1>
          <p className="text-[11px] text-muted-foreground mb-5">Choose a username and password</p>
          <RegisterForm />
          <p className="text-[11px] text-muted-foreground mt-4 text-center">
            Already have an account?{" "}
            <Link to={ROUTES.LOGIN} className="text-foreground underline underline-offset-2">
              Sign in
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}
