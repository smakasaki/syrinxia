export const ROUTES = {
  HOME: "/",
  LOGIN: "/login",
  REGISTER: "/register",
  FILE_PATTERN: "/files/:id",
  FILE: (id: string) => `/files/${id}`,
} as const;
