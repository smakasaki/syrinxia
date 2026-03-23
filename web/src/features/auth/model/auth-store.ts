import { create } from "zustand";
import { me } from "@/shared/api/generated";
import type { AuthUser } from "@/shared/api/types";

interface AuthState {
  user: AuthUser | null;
  initialized: boolean;
  setUser: (user: AuthUser) => void;
  logout: () => void;
  initialize: () => Promise<void>;
}

export const useAuthStore = create<AuthState>()((set, get) => ({
  user: (() => {
    const raw = localStorage.getItem("user");
    if (!raw) return null;
    try {
      return JSON.parse(raw) as AuthUser;
    } catch {
      return null;
    }
  })(),
  initialized: false,
  setUser: (user) => {
    localStorage.setItem("user", JSON.stringify(user));
    set({ user });
  },
  logout: () => {
    localStorage.removeItem("user");
    set({ user: null });
  },
    initialize: async () => {
    try {
      const res = await me();
      const u = res.data as { id?: string; username?: string; role?: string };
      const user: AuthUser = { id: u.id ?? "", username: u.username ?? "", role: u.role ?? "" };
      get().setUser(user);
    } catch {
      get().logout();
    } finally {
      set({ initialized: true });
    }
  },
}));
