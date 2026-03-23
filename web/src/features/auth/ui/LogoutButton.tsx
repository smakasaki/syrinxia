import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Button } from "@/components/ui/button";
import { logout } from "@/shared/api/generated";
import { ROUTES } from "@/shared/config/routes";
import { useAuthStore } from "../model/auth-store";

export function LogoutButton() {
  const navigate = useNavigate();
  const clearUser = useAuthStore((s) => s.logout);
  const [loading, setLoading] = useState(false);

  async function handleLogout() {
    setLoading(true);
    try {
      await logout();
    } catch {
      // server error is non-critical; proceed with local cleanup
    } finally {
      setLoading(false);
    }
    clearUser();
    void navigate(ROUTES.LOGIN);
  }

  return (
    <Button variant="ghost" size="sm" disabled={loading} onClick={() => void handleLogout()}>
      {loading ? "Signing out…" : "Sign out"}
    </Button>
  );
}
