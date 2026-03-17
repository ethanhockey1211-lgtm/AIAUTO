"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

const NAV = [
  { href: "/",             label: "Dashboard",    icon: "📊" },
  { href: "/leads",        label: "Leads",        icon: "👤" },
  { href: "/campaigns",    label: "Campaigns",    icon: "📢" },
  { href: "/appointments", label: "Appointments", icon: "📅" },
];

export default function Sidebar() {
  const pathname = usePathname();
  return (
    <aside className="w-56 min-h-screen bg-white border-r border-gray-200 flex flex-col">
      <div className="px-6 py-5 border-b border-gray-200">
        <span className="text-lg font-bold text-brand-600">SalesFunnel</span>
        <span className="ml-1 text-xs text-gray-400">AI</span>
      </div>
      <nav className="flex-1 py-4">
        {NAV.map(({ href, label, icon }) => {
          const active = href === "/" ? pathname === "/" : pathname.startsWith(href);
          return (
            <Link
              key={href}
              href={href}
              className={`flex items-center gap-3 px-6 py-2.5 text-sm font-medium rounded-lg mx-2 mb-1 transition-colors ${
                active
                  ? "bg-brand-50 text-brand-700"
                  : "text-gray-600 hover:bg-gray-100"
              }`}
            >
              <span>{icon}</span>
              {label}
            </Link>
          );
        })}
      </nav>
      <div className="px-6 py-4 text-xs text-gray-400 border-t border-gray-200">
        <a
          href={`${process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:8080"}/swagger`}
          target="_blank"
          rel="noopener noreferrer"
          className="hover:text-brand-600"
        >
          API Docs ↗
        </a>
      </div>
    </aside>
  );
}
