import type { Metadata } from "next";
import { ShieldAlert, UserRound } from "lucide-react";
import { Suspense } from "react";
import { RoleBadge } from "@/components/badges";
import { api } from "@/lib/api";
import { CreateUserForm } from "./create-user-form";

export const metadata: Metadata = { title: "Users" };

async function UsersContent() {
  const me = await api.me();
  if (!me.roles.includes("Admin")) {
    return (
      <div className="card flex flex-col items-center py-12 text-center">
        <ShieldAlert className="size-8 text-slate-400" aria-hidden />
        <p className="mt-3 text-sm font-medium text-slate-900">Administrators only</p>
        <p className="mt-1 text-sm text-slate-500">Ask an administrator to create or change accounts.</p>
      </div>
    );
  }

  const users = await api.listUsers();
  return (
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
      <div className="overflow-hidden rounded-xl border border-slate-200/80 bg-white shadow-xs">
        <ul className="divide-y divide-slate-100">
          {users.map((user) => (
            <li key={user.id} className="flex items-center gap-3 px-5 py-4">
              <span className="grid size-9 place-items-center rounded-full bg-slate-100 text-slate-500">
                <UserRound className="size-4" aria-hidden />
              </span>
              <span className="min-w-0 flex-1 truncate text-sm font-medium text-slate-900">
                {user.email}
                {user.email === me.email && <span className="ml-2 text-xs font-normal text-slate-500">(you)</span>}
              </span>
              <span className="flex gap-1">
                {user.roles.map((role) => (
                  <RoleBadge key={role} role={role} />
                ))}
              </span>
            </li>
          ))}
        </ul>
      </div>
      <CreateUserForm />
    </div>
  );
}

export default function UsersPage() {
  return (
    <div className="space-y-6">
      <header>
        <h1 className="page-title">Users</h1>
        <p className="page-subtitle">Staff accounts. Clerks register deliveries and returns; administrators can also manage accounts.</p>
      </header>
      <Suspense fallback={<div className="card h-48 animate-pulse" />}>
        <UsersContent />
      </Suspense>
    </div>
  );
}
