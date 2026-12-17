import Link from "next/link";
import { ChevronLeft, ChevronRight, ChevronRightIcon, Inbox } from "lucide-react";
import { CategoryBadge, StatusBadge } from "@/components/badges";
import { LocalTime } from "@/components/local-time";
import { api } from "@/lib/api";
import { formatAmount, formatKm, maskCustomerId } from "@/lib/format";
import type { Rental, StatusFilter } from "@/lib/types";

const PAGE_SIZE = 15;

function matches(rental: Rental, query: string): boolean {
  if (!query) return true;
  const q = query.toLowerCase().replace(/\s+/g, "");
  return [rental.bookingNumber, rental.registrationNumber, rental.customerId].some((value) =>
    value.toLowerCase().replace(/\s+/g, "").includes(q),
  );
}

function pageHref(status: StatusFilter, query: string, page: number): string {
  const params = new URLSearchParams();
  if (status !== "all") params.set("status", status);
  if (query) params.set("q", query);
  if (page > 1) params.set("page", String(page));
  const s = params.toString();
  return s ? `/?${s}` : "/";
}

const rentalHref = (r: Rental) => `/rentals/${encodeURIComponent(r.bookingNumber)}`;
const returnHref = (r: Rental) => `/returns/new?booking=${encodeURIComponent(r.bookingNumber)}`;

export async function RentalsTable({ status, query, page }: { status: StatusFilter; query: string; page: number }) {
  const all = (await api.listRentals(status)).filter((r) => matches(r, query));
  const pages = Math.max(1, Math.ceil(all.length / PAGE_SIZE));
  const current = Math.min(page, pages);
  const rentals = all.slice((current - 1) * PAGE_SIZE, current * PAGE_SIZE);

  if (all.length === 0) {
    return (
      <div className="card flex flex-col items-center py-12 text-center">
        <span className="grid size-12 place-items-center rounded-full bg-slate-100 text-slate-500">
          <Inbox className="size-6" aria-hidden />
        </span>
        <p className="mt-4 text-sm font-medium text-slate-900">{query ? "No rentals match your search" : "No rentals yet"}</p>
        <p className="mt-1 text-sm text-slate-500">
          {query ? "Try another booking number, registration number or customer." : "Register the first delivery to get started."}
        </p>
        {!query && (
          <Link href="/deliveries/new" className="btn-primary mt-6">
            New delivery
          </Link>
        )}
      </div>
    );
  }

  return (
    <div className="overflow-hidden rounded-xl border border-slate-200/80 bg-white shadow-xs">
      {/* Cards on small screens */}
      <ul className="divide-y divide-slate-100 md:hidden">
        {rentals.map((rental) => (
          <li key={rental.bookingNumber}>
            <Link href={rentalHref(rental)} className="flex items-center gap-3 px-4 py-4 hover:bg-slate-50">
              <div className="min-w-0 flex-1 space-y-1.5">
                <div className="flex items-center justify-between gap-2">
                  <span className="font-medium text-slate-900">{rental.bookingNumber}</span>
                  <StatusBadge status={rental.status} />
                </div>
                <div className="flex flex-wrap items-center gap-2 text-sm text-slate-600">
                  <span className="font-mono">{rental.registrationNumber}</span>
                  <CategoryBadge category={rental.carCategory} />
                </div>
                <div className="flex justify-between text-xs text-slate-500">
                  <LocalTime iso={rental.deliveredAt} />
                  <span className="font-medium tabular-nums text-slate-900">
                    {rental.price === null ? "Price at return" : formatAmount(rental.price)}
                  </span>
                </div>
              </div>
              <ChevronRightIcon className="size-4 text-slate-400" aria-hidden />
            </Link>
          </li>
        ))}
      </ul>

      {/* Table on larger screens */}
      <div className="hidden overflow-x-auto md:block">
        <table className="min-w-full divide-y divide-slate-200 text-sm">
          <thead className="bg-slate-50/80 text-left text-xs font-medium tracking-wide text-slate-500 uppercase">
            <tr>
              <th scope="col" className="px-4 py-3">Booking</th>
              <th scope="col" className="px-4 py-3">Car</th>
              <th scope="col" className="hidden px-4 py-3 2xl:table-cell">Customer</th>
              <th scope="col" className="px-4 py-3">Delivered</th>
              <th scope="col" className="hidden px-4 py-3 2xl:table-cell">Returned</th>
              <th scope="col" className="px-4 py-3 text-right">Days</th>
              <th scope="col" className="px-4 py-3 text-right">Distance</th>
              <th scope="col" className="px-4 py-3 text-right">Price</th>
              <th scope="col" className="px-4 py-3">Status</th>
              <th scope="col" className="px-4 py-3"><span className="sr-only">Actions</span></th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {rentals.map((rental) => (
              <tr key={rental.bookingNumber} className="transition-colors hover:bg-slate-50/80">
                <td className="px-4 py-3 font-medium whitespace-nowrap">
                  <Link href={rentalHref(rental)} className="link">
                    {rental.bookingNumber}
                  </Link>
                </td>
                <td className="px-4 py-3 whitespace-nowrap">
                  <div className="font-mono text-slate-900">{rental.registrationNumber}</div>
                  <div className="mt-1">
                    <CategoryBadge category={rental.carCategory} />
                  </div>
                </td>
                <td className="hidden px-4 py-3 font-mono whitespace-nowrap text-slate-600 2xl:table-cell" title="Shown in full on the rental page">
                  {maskCustomerId(rental.customerId)}
                </td>
                <td className="px-4 py-3 whitespace-nowrap text-slate-600">
                  <LocalTime iso={rental.deliveredAt} />
                </td>
                <td className="hidden px-4 py-3 whitespace-nowrap text-slate-600 2xl:table-cell">
                  {rental.returnedAt ? <LocalTime iso={rental.returnedAt} /> : <span className="text-slate-400">—</span>}
                </td>
                <td className="px-4 py-3 text-right tabular-nums">{rental.rentalDays ?? <span className="text-slate-400">—</span>}</td>
                <td className="px-4 py-3 text-right whitespace-nowrap tabular-nums">
                  {rental.drivenKm === null ? <span className="text-slate-400">—</span> : formatKm(rental.drivenKm)}
                </td>
                <td className="px-4 py-3 text-right font-semibold tabular-nums">
                  {rental.price === null ? <span className="font-normal text-slate-400">—</span> : formatAmount(rental.price)}
                </td>
                <td className="px-4 py-3">
                  <StatusBadge status={rental.status} />
                </td>
                <td className="px-4 py-3 text-right whitespace-nowrap">
                  {rental.status === "Active" && (
                    <Link href={returnHref(rental)} className="btn-secondary px-3 py-1.5 text-xs">
                      Register return
                    </Link>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="flex items-center justify-between gap-3 border-t border-slate-100 bg-slate-50/50 px-4 py-3 text-sm text-slate-600">
        <p>
          Showing <span className="font-medium text-slate-900">{(current - 1) * PAGE_SIZE + 1}</span>–
          <span className="font-medium text-slate-900">{(current - 1) * PAGE_SIZE + rentals.length}</span> of{" "}
          <span className="font-medium text-slate-900">{all.length}</span>
        </p>
        {pages > 1 && (
          <div className="flex gap-2">
            {current > 1 ? (
              <Link href={pageHref(status, query, current - 1)} className="btn-secondary px-2.5 py-1.5" aria-label="Previous page">
                <ChevronLeft className="size-4" aria-hidden />
              </Link>
            ) : (
              <span className="btn-secondary px-2.5 py-1.5 opacity-40" aria-hidden>
                <ChevronLeft className="size-4" />
              </span>
            )}
            {current < pages ? (
              <Link href={pageHref(status, query, current + 1)} className="btn-secondary px-2.5 py-1.5" aria-label="Next page">
                <ChevronRight className="size-4" aria-hidden />
              </Link>
            ) : (
              <span className="btn-secondary px-2.5 py-1.5 opacity-40" aria-hidden>
                <ChevronRight className="size-4" />
              </span>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
