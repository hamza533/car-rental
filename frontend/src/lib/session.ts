// The signed-in user's API token lives in an httpOnly cookie. Only server code reads it,
// so it never reaches browser JavaScript.

import { cookies } from "next/headers";

export const SESSION_COOKIE = "car_rental_session";

export async function getAccessToken(): Promise<string | undefined> {
  return (await cookies()).get(SESSION_COOKIE)?.value;
}

export async function setSession(accessToken: string, expiresInSeconds: number): Promise<void> {
  (await cookies()).set(SESSION_COOKIE, accessToken, {
    httpOnly: true,
    sameSite: "lax",
    // Set COOKIE_SECURE=true when the web app is served over HTTPS.
    secure: process.env.COOKIE_SECURE === "true",
    path: "/",
    maxAge: Math.max(60, Math.floor(expiresInSeconds)),
  });
}

export async function clearSession(): Promise<void> {
  (await cookies()).delete(SESSION_COOKIE);
}

/** Only same-site paths are allowed as a post-login destination. */
export function safeNextPath(value: unknown): string {
  return typeof value === "string" && value.startsWith("/") && !value.startsWith("//") && !value.startsWith("/\\")
    ? value
    : "/";
}
