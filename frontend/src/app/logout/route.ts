import { NextResponse } from "next/server";
import { SESSION_COOKIE } from "@/lib/session";

/** Ends an expired session: clears the cookie and goes to the login page. */
export function GET() {
  // A relative Location keeps the browser on the host it used, also behind Docker or a proxy.
  const response = new NextResponse(null, { status: 303, headers: { Location: "/login?expired=1" } });
  response.cookies.delete(SESSION_COOKIE);
  return response;
}
