"use client";

import { Calculator, CarFront, LogIn, TriangleAlert } from "lucide-react";
import { useActionState, useEffect, useState } from "react";
import { quoteReturnAction, registerReturnAction, type FormState, type QuoteResult } from "@/app/actions";
import { CategoryBadge } from "@/components/badges";
import { DateTimeField } from "@/components/date-time-field";
import { FormError } from "@/components/form-error";
import { LocalTime } from "@/components/local-time";
import { formatAmount, formatKm, maskCustomerId } from "@/lib/format";
import type { Rental } from "@/lib/types";

const normalise = (value: string) => value.trim().toUpperCase();

export function ReturnForm({ bookingNumber, activeRentals }: { bookingNumber?: string; activeRentals: Rental[] }) {
  const [state, formAction, pending] = useActionState<FormState, FormData>(registerReturnAction, {});
  const values = state.values ?? {};

  const [booking, setBooking] = useState(values.bookingNumber ?? bookingNumber ?? "");
  const [odometer, setOdometer] = useState(values.odometerKm ?? "");
  const [returnedAt, setReturnedAt] = useState("");
  const [preview, setPreview] = useState<{ key: string; result: QuoteResult } | null>(null);

  const rental = activeRentals.find((r) => normalise(r.bookingNumber) === normalise(booking));
  const ready = Boolean(rental && odometer && returnedAt);
  const key = `${booking}|${odometer}|${returnedAt}`;

  // Ask the API for the price shortly after the user stops typing.
  useEffect(() => {
    if (!ready) return;
    let cancelled = false;
    const timer = setTimeout(async () => {
      const result = await quoteReturnAction({ bookingNumber: booking, returnedAt, odometerKm: odometer });
      if (!cancelled) setPreview({ key, result });
    }, 350);
    return () => {
      cancelled = true;
      clearTimeout(timer);
    };
  }, [ready, booking, returnedAt, odometer, key]);

  const current = ready && preview?.key === key ? preview.result : null;

  return (
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
      <form action={formAction} className="card h-fit space-y-5">
        <FormError message={state.error} />

        <div className="field">
          <label htmlFor="bookingNumber">Booking number</label>
          <input
            id="bookingNumber"
            name="bookingNumber"
            list={activeRentals.length > 0 ? "active-bookings" : undefined}
            required
            maxLength={50}
            value={booking}
            onChange={(event) => setBooking(event.target.value)}
            className="input"
            autoComplete="off"
            placeholder="Start typing, or pick a car that is out"
          />
          {activeRentals.length > 0 && (
            <datalist id="active-bookings">
              {activeRentals.map((r) => (
                <option key={r.bookingNumber} value={r.bookingNumber}>
                  {r.registrationNumber}
                </option>
              ))}
            </datalist>
          )}
          {booking && !rental && (
            <p className="hint flex items-center gap-1 text-amber-700">
              <TriangleAlert className="size-3.5" aria-hidden /> No car is out on this booking number.
            </p>
          )}
        </div>

        <div className="grid gap-5 sm:grid-cols-[repeat(2,minmax(0,1fr))]">
          <DateTimeField id="returnedAtLocal" name="returnedAt" label="Date and time of return" defaultIso={values.returnedAt} onIsoChange={setReturnedAt} />
          <div className="field">
            <label htmlFor="odometerKm">Odometer reading (km)</label>
            <input
              id="odometerKm"
              name="odometerKm"
              type="number"
              inputMode="numeric"
              min={rental?.deliveryOdometerKm ?? 0}
              step={1}
              required
              value={odometer}
              onChange={(event) => setOdometer(event.target.value)}
              className="input tabular-nums"
            />
            {rental && <p className="hint">At delivery: {formatKm(rental.deliveryOdometerKm)}</p>}
          </div>
        </div>

        <div className="flex justify-end border-t border-slate-100 pt-5">
          <button type="submit" className="btn-primary" disabled={pending}>
            <LogIn className="size-4" aria-hidden />
            {pending ? "Registering…" : "Register return"}
          </button>
        </div>
      </form>

      <aside className="space-y-4">
        <section className="card" aria-labelledby="rental-summary">
          <div className="flex items-center gap-2">
            <CarFront className="size-4 text-slate-400" aria-hidden />
            <h2 id="rental-summary" className="card-title">
              Rental
            </h2>
          </div>
          {rental ? (
            <dl className="mt-4 space-y-2.5 text-sm">
              <div className="flex justify-between gap-3">
                <dt className="text-slate-500">Car</dt>
                <dd className="font-mono font-medium">{rental.registrationNumber}</dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="text-slate-500">Category</dt>
                <dd><CategoryBadge category={rental.carCategory} /></dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="text-slate-500">Customer</dt>
                <dd className="font-mono">{maskCustomerId(rental.customerId)}</dd>
              </div>
              <div className="flex justify-between gap-3">
                <dt className="text-slate-500">Delivered</dt>
                <dd className="text-right"><LocalTime iso={rental.deliveredAt} /></dd>
              </div>
            </dl>
          ) : (
            <p className="mt-3 text-sm text-slate-500">Enter a booking number to see the rental.</p>
          )}
        </section>

        <section className="card bg-slate-950 text-white ring-0" aria-labelledby="price-preview" aria-live="polite">
          <div className="flex items-center gap-2">
            <Calculator className="size-4 text-brand-200" aria-hidden />
            <h2 id="price-preview" className="text-sm font-semibold">
              Price preview
            </h2>
          </div>
          {current && "quote" in current ? (
            <>
              <p className="mt-4 text-3xl font-semibold tracking-tight tabular-nums">{formatAmount(current.quote.price)}</p>
              <dl className="mt-4 grid grid-cols-2 gap-3 text-sm">
                <div className="rounded-lg bg-white/5 p-3">
                  <dt className="text-xs text-slate-400">Days charged</dt>
                  <dd className="mt-0.5 font-medium tabular-nums">{current.quote.rentalDays}</dd>
                </div>
                <div className="rounded-lg bg-white/5 p-3">
                  <dt className="text-xs text-slate-400">Distance</dt>
                  <dd className="mt-0.5 font-medium tabular-nums">{formatKm(current.quote.drivenKm)}</dd>
                </div>
              </dl>
              <p className="mt-3 text-xs text-slate-400">Not saved until you register the return.</p>
            </>
          ) : current && "error" in current ? (
            <p className="mt-4 flex gap-2 text-sm text-amber-200">
              <TriangleAlert className="mt-0.5 size-4 shrink-0" aria-hidden />
              {current.error}
            </p>
          ) : (
            <p className="mt-4 text-sm text-slate-400">
              {ready ? "Calculating…" : "The price appears here once the booking, time and odometer reading are filled in."}
            </p>
          )}
        </section>
      </aside>
    </div>
  );
}
