import { CATEGORY_LABELS, type CarCategory, type RentalStatus } from "@/lib/types";

export function StatusBadge({ status }: { status: RentalStatus }) {
  const active = status === "Active";
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset ${
        active ? "bg-amber-50 text-amber-800 ring-amber-600/20" : "bg-emerald-50 text-emerald-800 ring-emerald-600/20"
      }`}
    >
      <span aria-hidden className={`size-1.5 rounded-full ${active ? "bg-amber-500" : "bg-emerald-500"}`} />
      {active ? "Out" : "Returned"}
    </span>
  );
}

export function CategoryBadge({ category }: { category: CarCategory }) {
  return (
    <span className="inline-flex items-center rounded-md bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-700 ring-1 ring-inset ring-slate-200">
      {CATEGORY_LABELS[category] ?? category}
    </span>
  );
}

export function RoleBadge({ role }: { role: string }) {
  const admin = role === "Admin";
  return (
    <span
      className={`inline-flex items-center rounded-md px-2 py-0.5 text-xs font-medium ring-1 ring-inset ${
        admin ? "bg-brand-50 text-brand-800 ring-brand-200" : "bg-slate-100 text-slate-700 ring-slate-200"
      }`}
    >
      {admin ? "Administrator" : role}
    </span>
  );
}
