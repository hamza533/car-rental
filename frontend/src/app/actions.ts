"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { ApiError, api } from "@/lib/api";
import type { ReturnQuote } from "@/lib/types";

export interface FormState {
  error?: string;
  values?: Record<string, string>;
}

function readValues(formData: FormData): Record<string, string> {
  const values: Record<string, string> = {};
  formData.forEach((value, key) => {
    if (typeof value === "string" && !key.startsWith("$")) values[key] = value;
  });
  return values;
}

/** Blank -> null (the API reports it as missing); otherwise must be a whole, non-negative number. */
function parseOdometer(value: string | undefined): number | null | "invalid" {
  if (!value?.trim()) return null;
  const km = Number(value);
  return Number.isInteger(km) ? km : "invalid";
}

export async function registerDeliveryAction(_previous: FormState, formData: FormData): Promise<FormState> {
  const values = readValues(formData);
  const odometerKm = parseOdometer(values.odometerKm);
  if (odometerKm === "invalid") {
    return { error: "Odometer reading must be a whole number of km.", values };
  }

  let bookingNumber: string;
  try {
    const rental = await api.registerDelivery({
      bookingNumber: values.bookingNumber ?? "",
      registrationNumber: values.registrationNumber ?? "",
      customerId: values.customerId ?? "",
      carCategory: values.carCategory ?? "",
      deliveredAt: values.deliveredAt || null,
      odometerKm,
    });
    bookingNumber = rental.bookingNumber;
  } catch (error) {
    if (error instanceof ApiError) return { error: error.message, values };
    throw error;
  }

  revalidatePath("/");
  revalidatePath(`/rentals/${encodeURIComponent(bookingNumber)}`);
  redirect(`/rentals/${encodeURIComponent(bookingNumber)}?registered=delivery`);
}

export async function registerReturnAction(_previous: FormState, formData: FormData): Promise<FormState> {
  const values = readValues(formData);
  const odometerKm = parseOdometer(values.odometerKm);
  if (odometerKm === "invalid") {
    return { error: "Odometer reading must be a whole number of km.", values };
  }

  let bookingNumber: string;
  try {
    const rental = await api.registerReturn({
      bookingNumber: values.bookingNumber ?? "",
      returnedAt: values.returnedAt || null,
      odometerKm,
    });
    bookingNumber = rental.bookingNumber;
  } catch (error) {
    if (error instanceof ApiError) return { error: error.message, values };
    throw error;
  }

  revalidatePath("/");
  revalidatePath(`/rentals/${encodeURIComponent(bookingNumber)}`);
  redirect(`/rentals/${encodeURIComponent(bookingNumber)}?registered=return`);
}

export type QuoteResult = { quote: ReturnQuote } | { error: string };

/** Price preview for the return form. Nothing is saved. */
export async function quoteReturnAction(input: {
  bookingNumber: string;
  returnedAt: string;
  odometerKm: string;
}): Promise<QuoteResult> {
  const odometerKm = parseOdometer(input.odometerKm);
  if (odometerKm === "invalid") return { error: "Odometer reading must be a whole number of km." };
  if (odometerKm === null || !input.bookingNumber.trim() || !input.returnedAt) {
    return { error: "Fill in the booking number, return time and odometer reading to see the price." };
  }

  try {
    const quote = await api.quoteReturn({
      bookingNumber: input.bookingNumber,
      returnedAt: input.returnedAt,
      odometerKm,
    });
    return { quote };
  } catch (error) {
    if (error instanceof ApiError) return { error: error.message };
    throw error;
  }
}

export interface CreateUserState {
  error?: string;
  created?: string;
  values?: Record<string, string>;
}

export async function createUserAction(_previous: CreateUserState, formData: FormData): Promise<CreateUserState> {
  const values = readValues(formData);
  try {
    const user = await api.createUser({
      email: values.email ?? "",
      password: values.password ?? "",
      role: values.role ?? "",
    });
    revalidatePath("/users");
    return { created: user.email };
  } catch (error) {
    if (error instanceof ApiError) return { error: error.message, values: { ...values, password: "" } };
    throw error;
  }
}
