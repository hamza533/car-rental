"use client";

import { RotateCcw, ServerCrash } from "lucide-react";

export default function ErrorPage({ error, reset }: { error: Error & { digest?: string }; reset: () => void }) {
  return (
    <div className="card mx-auto flex max-w-lg flex-col items-center py-12 text-center">
      <span className="grid size-12 place-items-center rounded-full bg-red-50 text-red-600">
        <ServerCrash className="size-6" aria-hidden />
      </span>
      <h1 className="mt-4 text-lg font-semibold text-slate-900">Something went wrong</h1>
      <p className="mt-1 text-sm text-slate-500">
        {error.name === "ApiError" ? error.message : "The page could not be loaded. Is the rental service running?"}
      </p>
      <button type="button" onClick={reset} className="btn-primary mt-6">
        <RotateCcw className="size-4" aria-hidden />
        Try again
      </button>
    </div>
  );
}
