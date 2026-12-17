const amount = new Intl.NumberFormat("en-US", {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

const rate = new Intl.NumberFormat("en-US", {
  minimumFractionDigits: 2,
  maximumFractionDigits: 4,
});

const integer = new Intl.NumberFormat("en-US", { maximumFractionDigits: 0 });

export const formatAmount = (value: number) => amount.format(value);
export const formatRate = (value: number) => rate.format(value);
export const formatKm = (value: number) => `${integer.format(value)} km`;

/** Shows only the last four characters of a personal identity number. */
export function maskCustomerId(value: string): string {
  const visible = value.slice(-4);
  return value.length <= 4 ? value : `••••${visible}`;
}
