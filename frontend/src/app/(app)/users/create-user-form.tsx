"use client";

import { UserPlus } from "lucide-react";
import { useActionState } from "react";
import { createUserAction, type CreateUserState } from "@/app/actions";
import { Alert } from "@/components/alert";
import { ROLES } from "@/lib/types";

export function CreateUserForm() {
  const [state, formAction, pending] = useActionState<CreateUserState, FormData>(createUserAction, {});
  const values = state.values ?? {};

  return (
    <form key={state.created ?? "form"} action={formAction} className="card h-fit space-y-4">
      <div className="flex items-center gap-2">
        <UserPlus className="size-4 text-slate-400" aria-hidden />
        <h2 className="card-title">Add a user</h2>
      </div>
      {state.error && <Alert tone="error">{state.error}</Alert>}
      {state.created && <Alert tone="success">Account created for {state.created}.</Alert>}
      <div className="field">
        <label htmlFor="email">E-mail</label>
        <input id="email" name="email" type="email" required autoComplete="off" defaultValue={values.email} className="input" />
      </div>
      <div className="field">
        <label htmlFor="password">Temporary password</label>
        <input id="password" name="password" type="password" required minLength={8} autoComplete="new-password" className="input" />
        <p className="hint">At least 8 characters, with upper and lower case, a digit and a symbol.</p>
      </div>
      <div className="field">
        <label htmlFor="role">Role</label>
        <select id="role" name="role" defaultValue={values.role ?? "Clerk"} className="input">
          {ROLES.map((role) => (
            <option key={role} value={role}>
              {role === "Admin" ? "Administrator" : role}
            </option>
          ))}
        </select>
      </div>
      <button type="submit" className="btn-primary w-full" disabled={pending}>
        {pending ? "Creating…" : "Create account"}
      </button>
    </form>
  );
}
