import Link from "next/link";
import { notFound } from "next/navigation";
import { ArrowLeft, CarFront, LogIn, ReceiptText } from "lucide-react";
import { Suspense } from "react";
import { Alert } from "@/components/alert";
import { CategoryBadge, StatusBadge } from "@/components/badges";
import { LocalTime } from "@/components/local-time";
import { PrintButton } from "@/components/print-button";
import { api } from "@/lib/api";
import { formatAmount, formatKm, formatRate } from "@/lib/format";

type Props = PageProps<"/rentals/[bookingNumber]">;

function Row({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="flex justify-between gap-4 py-2.5 text-sm">
      <dt className="text-slate-500">{label}</dt>
      <dd className="text-right font-medium text-slate-900">{children}</dd>
    </div>
  );
}

async function RentalDetails({ params, searchParams }: Props) {
  const { bookingNumber } = await params;
  const { registered } = await searchParams;
  const [rental, pricing] = await Promise.all([api.getRental(decodeURIComponent(bookingNumber)), api.getPricing()]);

  if (!rental) notFound();

  const formula = pricing.formulas.find((f) => f.category === rental.carCategory)?.formula;

  return (
    <div className="space-y-6">
      <Link href="/" className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-500 hover:text-slate-900 print:hidden">
        <ArrowLeft className="size-4" aria-hidden /> Dashboard
      </Link>

      {registered === "delivery" && (
        <Alert tone="success" title="Delivery registered">
          The car is now out with the customer. The price is calculated when it is returned.
        </Alert>
      )}
      {registered === "return" && (
        <Alert tone="success" title="Return registered">
          The rental is closed and the price below is final.
        </Alert>
      )}

      <div className="flex flex-wrap items-start justify-between gap-4">
        <header>
          <p className="text-sm font-medium text-slate-500">Booking</p>
          <h1 className="page-title mt-0.5 flex items-center gap-3">
            {rental.bookingNumber} <StatusBadge status={rental.status} />
          </h1>
        </header>
        <div className="flex gap-2">
          <PrintButton label={rental.status === "Returned" ? "Print receipt" : "Print"} />
          {rental.status === "Active" && (
            <Link href={`/returns/new?booking=${encodeURIComponent(rental.bookingNumber)}`} className="btn-primary print:hidden">
              <LogIn className="size-4" aria-hidden />
              Register return
            </Link>
          )}
        </div>
      </div>

      <div className="grid gap-6 md:grid-cols-2">
        <section className="card" aria-labelledby="delivery-heading">
          <div className="flex items-center gap-2">
            <CarFront className="size-4 text-slate-400" aria-hidden />
            <h2 id="delivery-heading" className="card-title">
              Delivery
            </h2>
          </div>
          <dl className="mt-3 divide-y divide-slate-100">
            <Row label="Registration number">
              <span className="font-mono">{rental.registrationNumber}</span>
            </Row>
            <Row label="Car category">
              <CategoryBadge category={rental.carCategory} />
            </Row>
            <Row label="Customer">
              <span className="font-mono">{rental.customerId}</span>
            </Row>
            <Row label="Delivered">
              <LocalTime iso={rental.deliveredAt} />
            </Row>
            <Row label="Odometer at delivery">{formatKm(rental.deliveryOdometerKm)}</Row>
            <Row label="Base daily rate (locked)">{formatRate(rental.baseDailyRate)}</Row>
            <Row label="Base km price (locked)">{formatRate(rental.baseKmPrice)}</Row>
          </dl>
        </section>

        <section className="card" aria-labelledby="price-heading">
          <div className="flex items-center gap-2">
            <ReceiptText className="size-4 text-slate-400" aria-hidden />
            <h2 id="price-heading" className="card-title">
              Return and price
            </h2>
          </div>
          {rental.status === "Active" ? (
            <div className="mt-6 rounded-lg border border-dashed border-slate-300 p-6 text-center">
              <p className="text-sm font-medium text-slate-900">The car is still out</p>
              <p className="mt-1 text-sm text-slate-500">The price is calculated when the return is registered.</p>
            </div>
          ) : (
            <>
              <dl className="mt-3 divide-y divide-slate-100">
                <Row label="Returned">
                  <LocalTime iso={rental.returnedAt!} />
                </Row>
                <Row label="Odometer at return">{formatKm(rental.returnOdometerKm!)}</Row>
                <Row label="Days charged">{rental.rentalDays}</Row>
                <Row label="Distance driven">{formatKm(rental.drivenKm!)}</Row>
                {formula && (
                  <Row label="Formula">
                    <code className="font-mono text-xs font-normal text-slate-600">{formula}</code>
                  </Row>
                )}
              </dl>
              <div className="mt-4 flex items-baseline justify-between rounded-xl bg-slate-950 px-5 py-4 text-white print:bg-white print:text-slate-900 print:ring-1 print:ring-slate-300">
                <span className="text-sm font-medium text-slate-300 print:text-slate-600">Rental price</span>
                <span className="text-3xl font-semibold tracking-tight tabular-nums">{formatAmount(rental.price!)}</span>
              </div>
            </>
          )}
        </section>
      </div>
    </div>
  );
}

export default function RentalPage(props: Props) {
  return (
    <Suspense fallback={<div className="card h-64 animate-pulse" />}>
      <RentalDetails {...props} />
    </Suspense>
  );
}
