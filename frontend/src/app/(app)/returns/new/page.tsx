import type { Metadata } from "next";
import Link from "next/link";
import { ArrowLeft } from "lucide-react";
import { Suspense } from "react";
import { api } from "@/lib/api";
import { ReturnForm } from "./return-form";

export const metadata: Metadata = { title: "Register return" };

async function ReturnFormWithBooking({ searchParams }: { searchParams: PageProps<"/returns/new">["searchParams"] }) {
  const [{ booking }, activeRentals] = await Promise.all([searchParams, api.listRentals("active")]);
  return <ReturnForm bookingNumber={typeof booking === "string" ? booking : undefined} activeRentals={activeRentals} />;
}

export default function NewReturnPage({ searchParams }: PageProps<"/returns/new">) {
  return (
    <div className="mx-auto max-w-5xl space-y-6">
      <Link href="/" className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-500 hover:text-slate-900">
        <ArrowLeft className="size-4" aria-hidden /> Dashboard
      </Link>
      <header>
        <h1 className="page-title">Register returned car</h1>
        <p className="page-subtitle">Check the price in the preview, then register the return to close the rental.</p>
      </header>
      <Suspense fallback={<div className="card h-72 animate-pulse" />}>
        <ReturnFormWithBooking searchParams={searchParams} />
      </Suspense>
    </div>
  );
}
