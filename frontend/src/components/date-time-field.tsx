"use client";

import { useEffect, useState } from "react";

function toLocalInputValue(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

function toIso(localValue: string): string {
  if (!localValue) return "";
  const date = new Date(localValue);
  return Number.isNaN(date.getTime()) ? "" : date.toISOString();
}

/**
 * A date/time picker in the user's local time. The value submitted with the form is
 * an ISO 8601 timestamp in UTC, so the server never has to guess the time zone.
 */
export function DateTimeField({
  id,
  name,
  label,
  defaultIso,
  onIsoChange,
}: {
  id: string;
  name: string;
  label: string;
  defaultIso?: string;
  /** Called with the UTC ISO value whenever the user changes the time. */
  onIsoChange?: (iso: string) => void;
}) {
  const [local, setLocal] = useState("");

  useEffect(() => {
    onIsoChange?.(toIso(local));
  }, [local, onIsoChange]);

  // Filled in after mount: the server does not know the user's time zone or "now".
  useEffect(() => {
    const initial = defaultIso ? new Date(defaultIso) : new Date();
    // eslint-disable-next-line react-hooks/set-state-in-effect -- one-time initialisation from the browser clock
    setLocal(toLocalInputValue(Number.isNaN(initial.getTime()) ? new Date() : initial));
  }, [defaultIso]);

  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <div className="flex gap-2">
        <input
          id={id}
          type="datetime-local"
          required
          value={local}
          onChange={(event) => setLocal(event.target.value)}
          className="input min-w-0 flex-1"
        />
        <button type="button" className="btn-secondary shrink-0" onClick={() => setLocal(toLocalInputValue(new Date()))}>
          Now
        </button>
      </div>
      <input type="hidden" name={name} value={toIso(local)} />
      <p className="hint">Your local time.</p>
    </div>
  );
}
