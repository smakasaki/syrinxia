import { API_URL, ApiError } from "./client";

export { ApiError } from "./client";

export async function apiFetchMutator<T>(
  url: string,
  options: RequestInit = {},
): Promise<T> {
  const res = await fetch(`${API_URL}${url}`, {
    ...options,
    credentials: "include",
  });

  if (!res.ok) {
    let message = res.statusText;
    try {
      const body = (await res.json()) as { message?: string };
      if (body.message) message = body.message;
    } catch {
      // ignore parse error
    }
    throw new ApiError(res.status, message);
  }

  let data: unknown;
  if (res.status === 204) {
    data = undefined;
  } else {
    const contentType = res.headers.get("content-type") ?? "";
    data = contentType.includes("application/json") ? await res.json() : await res.blob();
  }

  return { data, status: res.status, headers: res.headers } as T;
}
