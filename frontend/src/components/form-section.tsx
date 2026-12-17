import type { LucideIcon } from "lucide-react";

/** A titled block of form fields: title on the left, fields on the right (stacked on small screens). */
export function FormSection({
  icon: Icon,
  title,
  description,
  children,
}: {
  icon: LucideIcon;
  title: string;
  description?: string;
  children: React.ReactNode;
}) {
  return (
    <fieldset className="grid gap-6 p-6 md:grid-cols-[12rem_minmax(0,1fr)]">
      <legend className="sr-only">{title}</legend>
      <div>
        <div className="flex items-center gap-2">
          <Icon className="size-4 text-brand-600" aria-hidden />
          <p className="text-sm font-semibold text-slate-900" aria-hidden>
            {title}
          </p>
        </div>
        {description && <p className="mt-1 text-xs text-slate-500">{description}</p>}
      </div>
      <div className="grid gap-5 sm:grid-cols-[repeat(2,minmax(0,1fr))]">{children}</div>
    </fieldset>
  );
}
