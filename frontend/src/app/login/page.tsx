import type { Metadata } from "next";
import { CarFront, Gauge, ReceiptText, ShieldCheck } from "lucide-react";
import { Suspense } from "react";
import { LoginForm } from "./login-form";

export const metadata: Metadata = { title: "Sign in" };

const FEATURES = [
  { icon: CarFront, text: "Register deliveries and returns in seconds" },
  { icon: ReceiptText, text: "Prices calculated automatically per car category" },
  { icon: Gauge, text: "See every car that is out right now" },
];

async function LoginFormWithParams({ searchParams }: { searchParams: PageProps<"/login">["searchParams"] }) {
  const { next, expired } = await searchParams;
  return <LoginForm next={typeof next === "string" ? next : "/"} expired={expired === "1"} />;
}

export default function LoginPage({ searchParams }: PageProps<"/login">) {
  return (
    <div className="grid min-h-screen lg:grid-cols-2">
      <aside className="relative hidden overflow-hidden bg-slate-950 p-12 text-white lg:flex lg:flex-col lg:justify-between">
        <div
          aria-hidden
          className="absolute inset-0 bg-[radial-gradient(60rem_40rem_at_-10%_-10%,var(--color-brand-700),transparent_60%),radial-gradient(40rem_30rem_at_110%_110%,var(--color-brand-900),transparent_60%)] opacity-80"
        />
        <div className="relative flex items-center gap-3">
          <span className="grid size-10 place-items-center rounded-xl bg-white/10 ring-1 ring-white/20">
            <CarFront className="size-5" aria-hidden />
          </span>
          <span className="text-lg font-semibold tracking-tight">Car Rental</span>
        </div>
        <div className="relative max-w-md space-y-8">
          <h2 className="text-3xl font-semibold leading-tight tracking-tight">
            Rental operations, from hand-out to final price.
          </h2>
          <ul className="space-y-4 text-sm text-slate-300">
            {FEATURES.map(({ icon: Icon, text }) => (
              <li key={text} className="flex items-center gap-3">
                <span className="grid size-8 place-items-center rounded-lg bg-white/10">
                  <Icon className="size-4" aria-hidden />
                </span>
                {text}
              </li>
            ))}
          </ul>
        </div>
        <p className="relative flex items-center gap-2 text-xs text-slate-400">
          <ShieldCheck className="size-4" aria-hidden /> For rental staff only. Every action requires sign-in.
        </p>
      </aside>

      <main className="flex items-center justify-center px-6 py-12">
        <div className="w-full max-w-sm space-y-8">
          <div className="flex items-center gap-3 lg:hidden">
            <span className="grid size-10 place-items-center rounded-xl bg-brand-600 text-white">
              <CarFront className="size-5" aria-hidden />
            </span>
            <span className="text-lg font-semibold tracking-tight">Car Rental</span>
          </div>
          <header>
            <h1 className="page-title">Sign in</h1>
            <p className="page-subtitle">Use the account your administrator gave you.</p>
          </header>
          <Suspense fallback={<div className="h-64 animate-pulse rounded-xl bg-slate-100" />}>
            <LoginFormWithParams searchParams={searchParams} />
          </Suspense>
        </div>
      </main>
    </div>
  );
}
