"use client";

import { CarFront, LogOut, UserRound } from "lucide-react";
import { useActionState } from "react";
import { registerDeliveryAction, type FormState } from "@/app/actions";
import { DateTimeField } from "@/components/date-time-field";
import { FormError } from "@/components/form-error";
import { FormSection } from "@/components/form-section";
import { CATEGORY_LABELS, type CarCategory } from "@/lib/types";

const CATEGORIES = Object.keys(CATEGORY_LABELS) as CarCategory[];

export function DeliveryForm() {
  const [state, formAction, pending] = useActionState<FormState, FormData>(registerDeliveryAction, {});
  const values = state.values ?? {};

  return (
    <form action={formAction} className="card divide-y divide-slate-100 p-0">
      {state.error && (
        <div className="p-6 pb-0">
          <FormError message={state.error} />
        </div>
      )}

      <FormSection icon={UserRound} title="Booking and customer" description="From the customer's booking confirmation.">
        <div className="field">
          <label htmlFor="bookingNumber">Booking number</label>
          <input id="bookingNumber" name="bookingNumber" required maxLength={50} defaultValue={values.bookingNumber} className="input" autoComplete="off" placeholder="e.g. B-1001" />
        </div>
        <div className="field">
          <label htmlFor="customerId">Personal identity number</label>
          <input id="customerId" name="customerId" required maxLength={50} defaultValue={values.customerId} className="input" autoComplete="off" placeholder="YYYYMMDD-XXXX" />
          <p className="hint">Or an equivalent ID, such as a passport number.</p>
        </div>
      </FormSection>

      <FormSection icon={CarFront} title="Car" description="The car being handed out.">
        <div className="field">
          <label htmlFor="registrationNumber">Registration number</label>
          <input id="registrationNumber" name="registrationNumber" required maxLength={20} defaultValue={values.registrationNumber} className="input font-mono uppercase" autoComplete="off" placeholder="ABC 123" />
        </div>
        <div className="field">
          <label htmlFor="carCategory">Car category</label>
          <select key={values.carCategory ?? ""} id="carCategory" name="carCategory" required defaultValue={values.carCategory ?? ""} className="input">
            <option value="" disabled>
              Choose a category
            </option>
            {CATEGORIES.map((category) => (
              <option key={category} value={category}>
                {CATEGORY_LABELS[category]}
              </option>
            ))}
          </select>
        </div>
      </FormSection>

      <FormSection icon={LogOut} title="Hand-out" description="When the car leaves, and its odometer reading.">
        <DateTimeField id="deliveredAtLocal" name="deliveredAt" label="Date and time of delivery" defaultIso={values.deliveredAt} />
        <div className="field">
          <label htmlFor="odometerKm">Odometer reading (km)</label>
          <input id="odometerKm" name="odometerKm" type="number" inputMode="numeric" min={0} step={1} required defaultValue={values.odometerKm} className="input tabular-nums" />
        </div>
      </FormSection>

      <div className="flex items-center justify-end gap-3 rounded-b-xl bg-slate-50/60 px-6 py-4">
        <button type="submit" className="btn-primary" disabled={pending}>
          <LogOut className="size-4" aria-hidden />
          {pending ? "Registering…" : "Register delivery"}
        </button>
      </div>
    </form>
  );
}
