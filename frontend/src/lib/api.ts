// Server-side client for the .NET API. Only imported from Server Components and
// Server Actions, so the browser never talks to the API directly (no CORS, the
// API address is read at runtime from API_URL, and the token stays in an httpOnly cookie).

import { redirect } from "next/navigation";
import { cache } from "react";
import { getAccessToken } from "./session";
import type {
  CurrentUser,
  LoginResponse,
  Pricing,
  RegisterDeliveryRequest,
  RegisterReturnRequest,
  Rental,
  ReturnQuote,
  StatusFilter,
  UserAccount,
} from "./types";

function apiUrl(): string {
  return (process.env.API_URL ?? "http://localhost:5080").replace(/\/$/, "");
}

/** An error response from the API (RFC 7807 problem details). */
export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly code?: string,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

async function send(path: string, init: RequestInit = {}, token?: string): Promise<Response> {
  try {
    return await fetch(`${apiUrl()}${path}`, {
      ...init,
      cache: "no-store",
      headers: {
        "Content-Type": "application/json",
        Accept: "application/json",
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...init.headers,
      },
    });
  } catch {
    throw new ApiError("The rental service is not reachable. Please try again.", 503);
  }
}

async function toError(response: Response): Promise<ApiError> {
  const problem = (await response.json().catch(() => null)) as {
    detail?: string;
    title?: string;
    code?: string;
  } | null;
  return new ApiError(
    problem?.detail ?? problem?.title ?? `Request failed with status ${response.status}.`,
    response.status,
    problem?.code,
  );
}

/** A call as the signed-in user. A missing or expired session goes back to the login page. */
async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const token = await getAccessToken();
  if (!token) redirect("/login");

  const response = await send(path, init, token);
  if (response.status === 401) redirect("/logout");
  if (response.status === 403) throw new ApiError("You do not have permission to do this.", 403, "Forbidden");
  if (!response.ok) throw await toError(response);

  return (await response.json()) as T;
}

export const api = {
  async login(email: string, password: string): Promise<LoginResponse> {
    const response = await send("/api/auth/login", { method: "POST", body: JSON.stringify({ email, password }) });
    if (!response.ok) throw await toError(response);
    return (await response.json()) as LoginResponse;
  },

  /** Cached per request: the layout and the user menu both need it. */
  me: cache(() => request<CurrentUser>("/api/auth/me")),

  listUsers: () => request<UserAccount[]>("/api/users"),

  createUser: (body: { email: string; password: string; role: string }) =>
    request<UserAccount>("/api/users", { method: "POST", body: JSON.stringify(body) }),

  listRentals: (status: StatusFilter = "all") =>
    request<Rental[]>(`/api/rentals?status=${encodeURIComponent(status)}`),

  async getRental(bookingNumber: string): Promise<Rental | null> {
    try {
      return await request<Rental>(`/api/rentals/${encodeURIComponent(bookingNumber)}`);
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) return null;
      throw error;
    }
  },

  getPricing: () => request<Pricing>("/api/pricing"),

  registerDelivery: (body: RegisterDeliveryRequest) =>
    request<Rental>("/api/deliveries", { method: "POST", body: JSON.stringify(body) }),

  registerReturn: (body: RegisterReturnRequest) =>
    request<Rental>("/api/returns", { method: "POST", body: JSON.stringify(body) }),

  quoteReturn: (body: RegisterReturnRequest) =>
    request<ReturnQuote>("/api/returns/quote", { method: "POST", body: JSON.stringify(body) }),
};
