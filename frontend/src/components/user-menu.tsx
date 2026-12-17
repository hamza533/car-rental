import { LogOut } from "lucide-react";
import { logoutAction } from "@/app/auth-actions";
import { api } from "@/lib/api";

export async function UserMenu({ compact = false }: { compact?: boolean }) {
  const user = await api.me();
  const role = user.roles.includes("Admin") ? "Administrator" : "Clerk";
  const initials = user.email.slice(0, 2).toUpperCase();

  if (compact) {
    return (
      <form action={logoutAction} className="flex items-center gap-2">
        <span className="grid size-8 place-items-center rounded-full bg-brand-600 text-xs font-semibold text-white" title={user.email}>
          {initials}
        </span>
        <button type="submit" className="rounded-lg p-2 text-slate-400 hover:bg-white/10 hover:text-white" aria-label="Sign out">
          <LogOut className="size-4" aria-hidden />
        </button>
      </form>
    );
  }

  return (
    <div className="flex items-center gap-3 rounded-xl bg-white/5 p-3 ring-1 ring-white/10">
      <span className="grid size-9 shrink-0 place-items-center rounded-full bg-brand-600 text-xs font-semibold text-white">
        {initials}
      </span>
      <div className="min-w-0 flex-1">
        <p className="truncate text-sm font-medium text-white" title={user.email}>
          {user.email}
        </p>
        <p className="text-xs text-slate-400">{role}</p>
      </div>
      <form action={logoutAction}>
        <button
          type="submit"
          className="rounded-lg p-2 text-slate-400 transition hover:bg-white/10 hover:text-white"
          aria-label="Sign out"
          title="Sign out"
        >
          <LogOut className="size-4" aria-hidden />
        </button>
      </form>
    </div>
  );
}
