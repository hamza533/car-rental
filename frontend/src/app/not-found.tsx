import Link from "next/link";
import { SearchX } from "lucide-react";

export default function NotFound() {
  return (
    <div className="flex min-h-[60vh] items-center justify-center px-4">
      <div className="card flex max-w-lg flex-col items-center py-12 text-center">
        <span className="grid size-12 place-items-center rounded-full bg-slate-100 text-slate-500">
          <SearchX className="size-6" aria-hidden />
        </span>
        <h1 className="mt-4 text-lg font-semibold text-slate-900">Not found</h1>
        <p className="mt-1 text-sm text-slate-500">There is no rental or page at this address.</p>
        <Link href="/" className="btn-primary mt-6">
          Back to the dashboard
        </Link>
      </div>
    </div>
  );
}
