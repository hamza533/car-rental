import { CircleAlert, CircleCheck, Info } from "lucide-react";

const TONES = {
  success: { icon: CircleCheck, className: "border-emerald-200 bg-emerald-50 text-emerald-900", iconClass: "text-emerald-600" },
  error: { icon: CircleAlert, className: "border-red-200 bg-red-50 text-red-900", iconClass: "text-red-600" },
  info: { icon: Info, className: "border-brand-200 bg-brand-50 text-brand-900", iconClass: "text-brand-600" },
} as const;

export function Alert({ tone, title, children }: { tone: keyof typeof TONES; title?: string; children?: React.ReactNode }) {
  const { icon: Icon, className, iconClass } = TONES[tone];
  return (
    <div role={tone === "error" ? "alert" : "status"} className={`flex gap-3 rounded-lg border px-4 py-3 text-sm ${className}`}>
      <Icon className={`mt-0.5 size-4 shrink-0 ${iconClass}`} aria-hidden />
      <div>
        {title && <p className="font-medium">{title}</p>}
        {children && <div className={title ? "mt-0.5 opacity-90" : undefined}>{children}</div>}
      </div>
    </div>
  );
}
