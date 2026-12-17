"use server";

import { redirect } from "next/navigation";
import { ApiError, api } from "@/lib/api";
import { clearSession, safeNextPath, setSession } from "@/lib/session";

export interface LoginState {
  error?: string;
  email?: string;
}

export async function loginAction(_previous: LoginState, formData: FormData): Promise<LoginState> {
  const email = String(formData.get("email") ?? "").trim();
  const password = String(formData.get("password") ?? "");
  if (!email || !password) return { error: "Enter your e-mail and password.", email };

  try {
    const token = await api.login(email, password);
    await setSession(token.accessToken, token.expiresIn);
  } catch (error) {
    if (error instanceof ApiError) return { error: error.message, email };
    throw error;
  }

  redirect(safeNextPath(formData.get("next")));
}

export async function logoutAction(): Promise<void> {
  await clearSession();
  redirect("/login");
}
