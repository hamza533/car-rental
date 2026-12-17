import { Tags } from "lucide-react";
import { api } from "@/lib/api";
import { formatRate } from "@/lib/format";
import { CATEGORY_LABELS } from "@/lib/types";

export async function PricingCard() {
  const pricing = await api.getPricing();

  return (
    <section className="card" aria-labelledby="pricing-heading">
      <div className="flex items-center gap-2">
        <Tags className="size-4 text-slate-400" aria-hidden />
        <h2 id="pricing-heading" className="card-title">
          Current rates
        </h2>
      </div>
      <p className="mt-1 text-xs text-slate-500">Locked in for each new delivery.</p>
      <dl className="mt-4 grid grid-cols-2 gap-3">
        <div className="rounded-lg bg-slate-50 p-3">
          <dt className="text-xs text-slate-500">Base daily rate</dt>
          <dd className="mt-1 text-lg font-semibold tabular-nums">{formatRate(pricing.baseDailyRate)}</dd>
        </div>
        <div className="rounded-lg bg-slate-50 p-3">
          <dt className="text-xs text-slate-500">Base km price</dt>
          <dd className="mt-1 text-lg font-semibold tabular-nums">{formatRate(pricing.baseKmPrice)}</dd>
        </div>
      </dl>
      <ul className="mt-5 space-y-3 border-t border-slate-100 pt-4 text-xs">
        {pricing.formulas.map((f) => (
          <li key={f.category}>
            <p className="font-medium text-slate-800">{CATEGORY_LABELS[f.category] ?? f.category}</p>
            <code className="mt-0.5 block font-mono text-slate-500">{f.formula}</code>
          </li>
        ))}
      </ul>
    </section>
  );
}
