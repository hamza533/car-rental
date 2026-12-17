import Link from "next/link";
import { CarFront, CircleCheckBig, Coins, LogIn, LogOut, Search } from "lucide-react";
import { Suspense } from "react";
import { PricingCard } from "@/components/pricing-card";
import { StatCard } from "@/components/stat-card";
import { api } from "@/lib/api";
import { formatAmount } from "@/lib/format";
import type { Rental, StatusFilter } from "@/lib/types";
import { RentalsTable } from "./rentals-table";

const FILTERS: { value: StatusFilter; label: string }[] = [
  { value: "all", label: "All" },
  { value: "active", label: "Out now" },
  { value: "returned", label: "Returned" },
];

const DAY_MS = 24 * 60 * 60 * 1000;

function parseStatus(value: string | string[] | undefined): StatusFilter {
  return FILTERS.some((f) => f.value === value) ? (value as StatusFilter) : "all";
}

function one(value: string | string[] | undefined): string {
  return typeof value === "string" ? value : "";
}

function hrefFor(status: StatusFilter, q: string): string {
  const params = new URLSearchParams();
  if (status !== "all") params.set("status", status);
  if (q) params.set("q", q);
  const query = params.toString();
  return query ? `/?${query}` : "/";
}

/** Figures for the summary tiles, as of the time of the request. */
function summarise(rentals: Rental[]) {
  const now = Date.now();
  const returnedWithin = (days: number) =>
    rentals.filter((r) => r.returnedAt && now - new Date(r.returnedAt).getTime() <= days * DAY_MS);
  return {
    out: rentals.filter((r) => r.status === "Active").length,
    returned7: returnedWithin(7).length,
    revenue30: returnedWithin(30).reduce((sum, r) => sum + (r.price ?? 0), 0),
  };
}

async function Stats() {
  const rentals = await api.listRentals("all");
  const { out, returned7, revenue30 } = summarise(rentals);

  return (
    <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
      <StatCard label="Cars out now" value={String(out)} hint="Delivered, not yet returned" icon={CarFront} accent="amber" />
      <StatCard label="Returned, last 7 days" value={String(returned7)} hint="Completed rentals" icon={CircleCheckBig} accent="emerald" />
      <StatCard label="Revenue, last 30 days" value={formatAmount(revenue30)} hint="From returned rentals" icon={Coins} accent="brand" />
      <StatCard label="All rentals" value={String(rentals.length)} hint="Since the system started" icon={LogOut} accent="slate" />
    </div>
  );
}

async function FilteredRentals({ searchParams }: { searchParams: PageProps<"/">["searchParams"] }) {
  const params = await searchParams;
  const status = parseStatus(params.status);
  const q = one(params.q).trim();
  const page = Math.max(1, Number.parseInt(one(params.page), 10) || 1);

  return (
    <section className="space-y-4" aria-labelledby="rentals-heading">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 id="rentals-heading" className="text-base font-semibold text-slate-900">
          Rentals
        </h2>
        <div className="flex flex-wrap items-center gap-3">
          <form action="/" className="relative">
            {status !== "all" && <input type="hidden" name="status" value={status} />}
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-slate-400" aria-hidden />
            <input
              type="search"
              name="q"
              defaultValue={q}
              placeholder="Search booking, car or customer"
              aria-label="Search rentals"
              className="input w-64 pl-9"
            />
          </form>
          <nav aria-label="Filter rentals" className="flex gap-1 rounded-lg bg-slate-200/60 p-1 text-sm">
            {FILTERS.map((filter) => (
              <Link
                key={filter.value}
                href={hrefFor(filter.value, q)}
                aria-current={filter.value === status ? "page" : undefined}
                className={`rounded-md px-3 py-1.5 font-medium transition ${
                  filter.value === status ? "bg-white text-slate-900 shadow-xs" : "text-slate-600 hover:text-slate-900"
                }`}
              >
                {filter.label}
              </Link>
            ))}
          </nav>
        </div>
      </div>
      <Suspense key={`${status}|${q}|${page}`} fallback={<div className="card h-64 animate-pulse" />}>
        <RentalsTable status={status} query={q} page={page} />
      </Suspense>
    </section>
  );
}

export default function DashboardPage({ searchParams }: PageProps<"/">) {
  return (
    <div className="space-y-8">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <header>
          <h1 className="page-title">Dashboard</h1>
          <p className="page-subtitle">Cars handed out and returned, with the calculated rental price.</p>
        </header>
        <div className="flex gap-2 print:hidden">
          <Link href="/returns/new" className="btn-secondary">
            <LogIn className="size-4" aria-hidden />
            Register return
          </Link>
          <Link href="/deliveries/new" className="btn-primary">
            <LogOut className="size-4" aria-hidden />
            New delivery
          </Link>
        </div>
      </div>

      <Suspense
        fallback={
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            {[0, 1, 2, 3].map((i) => (
              <div key={i} className="card h-28 animate-pulse" />
            ))}
          </div>
        }
      >
        <Stats />
      </Suspense>

      <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-6">
        <Suspense fallback={<div className="card h-64 animate-pulse" />}>
          <FilteredRentals searchParams={searchParams} />
        </Suspense>
        <aside className="max-w-xl">
          <Suspense fallback={<div className="card h-40 animate-pulse" />}>
            <PricingCard />
          </Suspense>
        </aside>
      </div>
    </div>
  );
}
