import type { Metadata } from "next";
import Link from "next/link";
import { ArrowLeft } from "lucide-react";
import { DeliveryForm } from "./delivery-form";

export const metadata: Metadata = { title: "New delivery" };

export default function NewDeliveryPage() {
  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <Link href="/" className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-500 hover:text-slate-900">
        <ArrowLeft className="size-4" aria-hidden /> Dashboard
      </Link>
      <header>
        <h1 className="page-title">Register car delivery</h1>
        <p className="page-subtitle">Record a car being handed out to a customer. The current rates are locked in for this rental.</p>
      </header>
      <DeliveryForm />
    </div>
  );
}
