export type CarCategory = "SmallCar" | "Combi" | "Truck";

export type RentalStatus = "Active" | "Returned";

export interface Rental {
  bookingNumber: string;
  registrationNumber: string;
  customerId: string;
  carCategory: CarCategory;
  deliveredAt: string;
  deliveryOdometerKm: number;
  baseDailyRate: number;
  baseKmPrice: number;
  returnedAt: string | null;
  returnOdometerKm: number | null;
  rentalDays: number | null;
  drivenKm: number | null;
  price: number | null;
  status: RentalStatus;
}

export interface Pricing {
  baseDailyRate: number;
  baseKmPrice: number;
  formulas: { category: CarCategory; formula: string }[];
}

export interface RegisterDeliveryRequest {
  bookingNumber: string;
  registrationNumber: string;
  customerId: string;
  carCategory: string;
  deliveredAt: string | null;
  odometerKm: number | null;
}

export interface RegisterReturnRequest {
  bookingNumber: string;
  returnedAt: string | null;
  odometerKm: number | null;
}

export type StatusFilter = "all" | "active" | "returned";

export const CATEGORY_LABELS: Record<CarCategory, string> = {
  SmallCar: "Small car",
  Combi: "Combi (estate)",
  Truck: "Truck",
};

export interface ReturnQuote {
  bookingNumber: string;
  rentalDays: number;
  drivenKm: number;
  price: number;
}

export interface LoginResponse {
  tokenType: string;
  accessToken: string;
  expiresIn: number;
}

export interface CurrentUser {
  email: string;
  roles: string[];
}

export interface UserAccount {
  id: string;
  email: string;
  roles: string[];
}

export const ROLES = ["Clerk", "Admin"] as const;
