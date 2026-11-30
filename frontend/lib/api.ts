export type ApiProblem = {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
  errors?: Record<string, string[]>;
};

export class ApiError extends Error {
  constructor(public readonly status: number, public readonly problem: ApiProblem) {
    super(problem.detail ?? problem.title ?? "The request could not be completed. Try again.");
  }
}

export async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  if (!path.startsWith("/api/v1/")) throw new Error("Use a portal API path.");
  const headers = new Headers(options.headers);
  headers.set("Accept", "application/json");
  const method = (options.method ?? "GET").toUpperCase();
  if (!["GET", "HEAD", "OPTIONS"].includes(method)) {
    const tokens = await request<{ token: string }>("/api/v1/auth/csrf", { signal: options.signal });
    headers.set("RequestVerificationToken", tokens.token);
  }
  if (options.body) headers.set("Content-Type", "application/json");
  let response: Response;
  try {
    response = await fetch(path, { ...options, headers, credentials: "same-origin", cache: "no-store", redirect: "error" });
  } catch (error) {
    if (!(error instanceof TypeError)) throw error;
    throw new ApiError(503, { title: "The server could not be reached.", detail: "Check your connection, then try again." });
  }
  if (!response.ok) {
    const problem: ApiProblem = response.headers.get("Content-Type")?.includes("json")
      ? await response.json() : { title: "The server could not complete this request. Try again." };
    throw new ApiError(response.status, problem);
  }
  if (response.status === 204) return undefined as T;
  if (!response.headers.get("Content-Type")?.includes("json")) {
    throw new ApiError(502, { detail: "The server returned an unexpected response. Reload the page and try again." });
  }
  return response.json() as Promise<T>;
}
