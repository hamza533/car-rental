"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { LayoutDashboard, LogIn, LogOut, Users } from "lucide-react";

const LINKS = [
  { href: "/", label: "Dashboard", icon: LayoutDashboard, adminOnly: false },
  { href: "/deliveries/new", label: "New delivery", icon: LogOut, adminOnly: false },
  { href: "/returns/new", label: "Register return", icon: LogIn, adminOnly: false },
  { href: "/users", label: "Users", icon: Users, adminOnly: true },
];

function isActive(href: string, pathname: string | null): boolean {
  if (!pathname) return false;
  return href === "/" ? pathname === "/" || pathname.startsWith("/rentals") : pathname.startsWith(href);
}

/** The navigation links; `pathname` is null while the current URL is not yet known. */
export function NavLinks({
  pathname,
  isAdmin,
  variant,
}: {
  pathname: string | null;
  isAdmin: boolean;
  variant: "sidebar" | "bar";
}) {
  return (
    <ul className={variant === "sidebar" ? "space-y-1" : "flex gap-1"}>
      {LINKS.filter((link) => isAdmin || !link.adminOnly).map(({ href, label, icon: Icon }) => {
        const active = isActive(href, pathname);
        return (
          <li key={href}>
            <Link
              href={href}
              aria-current={active ? "page" : undefined}
              className={`flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium whitespace-nowrap transition-colors ${
                active ? "bg-white/10 text-white" : "text-slate-400 hover:bg-white/5 hover:text-white"
              }`}
            >
              <Icon className={`size-4 ${active ? "text-brand-200" : ""}`} aria-hidden />
              {label}
            </Link>
          </li>
        );
      })}
    </ul>
  );
}

/** Highlights the link for the current page. Render inside <Suspense>. */
export function CurrentNavLinks({ isAdmin, variant }: { isAdmin: boolean; variant: "sidebar" | "bar" }) {
  return <NavLinks pathname={usePathname()} isAdmin={isAdmin} variant={variant} />;
}
