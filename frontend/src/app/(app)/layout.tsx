import Link from "next/link";
import { CarFront } from "lucide-react";
import { Suspense } from "react";
import { CurrentNavLinks, NavLinks } from "@/components/nav-link";
import { UserMenu } from "@/components/user-menu";
import { api } from "@/lib/api";

async function SignedInNav({ variant }: { variant: "sidebar" | "bar" }) {
  const user = await api.me();
  return <CurrentNavLinks isAdmin={user.roles.includes("Admin")} variant={variant} />;
}

function Brand() {
  return (
    <Link href="/" className="flex items-center gap-3 rounded-lg focus-visible:outline-2 focus-visible:outline-brand-500">
      <span className="grid size-9 place-items-center rounded-xl bg-brand-600 text-white shadow-sm shadow-brand-900/40">
        <CarFront className="size-5" aria-hidden />
      </span>
      <span className="leading-tight">
        <span className="block text-sm font-semibold tracking-tight text-white">Car Rental</span>
        <span className="block text-xs text-slate-400">Operations</span>
      </span>
    </Link>
  );
}

export default function AppLayout({ children }: LayoutProps<"/">) {
  return (
    <div className="min-h-screen lg:grid lg:grid-cols-[16rem_minmax(0,1fr)]">
      {/* Sidebar on large screens */}
      <aside className="sticky top-0 hidden h-screen flex-col bg-slate-950 px-4 py-6 lg:flex print:hidden">
        <div className="px-2">
          <Brand />
        </div>
        <nav aria-label="Main" className="mt-8 flex-1">
          <Suspense fallback={<NavLinks pathname={null} isAdmin={false} variant="sidebar" />}>
            <SignedInNav variant="sidebar" />
          </Suspense>
        </nav>
        <Suspense fallback={<div className="h-14 animate-pulse rounded-lg bg-white/5" />}>
          <UserMenu />
        </Suspense>
      </aside>

      {/* Top bar on small screens */}
      <header className="sticky top-0 z-10 bg-slate-950 px-4 py-3 lg:hidden print:hidden">
        <div className="flex items-center justify-between gap-3">
          <Brand />
          <Suspense fallback={null}>
            <UserMenu compact />
          </Suspense>
        </div>
        <nav aria-label="Main" className="-mx-1 mt-3 overflow-x-auto">
          <Suspense fallback={<NavLinks pathname={null} isAdmin={false} variant="bar" />}>
            <SignedInNav variant="bar" />
          </Suspense>
        </nav>
      </header>

      <main className="mx-auto w-full max-w-7xl px-4 py-8 sm:px-6 lg:px-10 lg:py-10">{children}</main>
    </div>
  );
}
