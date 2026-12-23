import React from "react";
import { NavLink } from "react-router-dom";
import { useAuth } from "../../../hooks/useauth";

const navItems = [
    {
        to: "/",
        label: "Dashboard",
        icon: (
            <svg
                className="h-5 w-5"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
            >
                <rect x="3" y="3" width="7" height="7" rx="1" />
                <rect x="14" y="3" width="7" height="7" rx="1" />
                <rect x="14" y="14" width="7" height="7" rx="1" />
                <rect x="3" y="14" width="7" height="7" rx="1" />
            </svg>
        ),
    },
    {
        to: "/tasks",
        label: "All Tasks",
        icon: (
            <svg
                className="h-5 w-5"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
            >
                <line x1="8" y1="6" x2="21" y2="6" />
                <line x1="8" y1="12" x2="21" y2="12" />
                <line x1="8" y1="18" x2="21" y2="18" />
                <circle cx="4" cy="6" r="1" />
                <circle cx="4" cy="12" r="1" />
                <circle cx="4" cy="18" r="1" />
            </svg>
        ),
    },
    {
        to: "/tasks/new",
        label: "Create Task",
        icon: (
            <svg
                className="h-5 w-5"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
            >
                <circle cx="12" cy="12" r="9" />
                <line x1="12" y1="8" x2="12" y2="16" />
                <line x1="8" y1="12" x2="16" y2="12" />
            </svg>
        ),
    },
    {
        to: "/calendar",
        label: "Activity Calendar",
        icon: <span>📅</span>
    },
    { to: "/audit", label: "Audit History", icon: <span>🧾</span> },
    {
        to: "/ai-suggestion",
        label: "AI Suggestions",
        badge: "Upcoming",
        icon: (
            <svg
                className="h-5 w-5"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
            >
                <path d="M12 2v4" />
                <path d="M12 18v4" />
                <path d="M4.93 4.93l2.83 2.83" />
                <path d="M16.24 16.24l2.83 2.83" />
                <path d="M2 12h4" />
                <path d="M18 12h4" />
                <path d="M4.93 19.07l2.83-2.83" />
                <path d="M16.24 7.76l2.83-2.83" />
                <circle cx="12" cy="12" r="4" />
            </svg>
        ),
    },
];

const getInitials = (name?: string) => {
    if (!name) return "?";

    return name
        .split(" ")
        .map((w) => w[0])
        .slice(0, 2)
        .join("")
        .toUpperCase();
};

const Sidebar: React.FC = () => {
    const { user, logout } = useAuth();

    const navClass = ({
        isActive,
    }: {
        isActive: boolean;
    }) =>
        `group flex items-center gap-3 rounded-2xl px-4 py-3 text-sm font-medium transition-all duration-200 ${isActive
            ? "bg-blue-600 text-white shadow-md"
            : "text-slate-600 hover:bg-slate-100 hover:text-slate-900"
        }`;

    return (
        <aside className="flex h-screen w-72 flex-col border-r border-slate-200 bg-white">
            {/* Logo */}
            <div className="border-b border-slate-200 px-6 py-5">
                <div className="flex items-center gap-3">
                    <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-blue-100 text-blue-600">
                        <svg
                            className="h-5 w-5"
                            viewBox="0 0 24 24"
                            fill="none"
                            stroke="currentColor"
                            strokeWidth="2.5"
                        >
                            <path d="M9 11l3 3L22 4" />
                            <path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11" />
                        </svg>
                    </div>

                    <div>
                        <h1 className="text-lg font-bold text-slate-900">
                            Task
                            <span className="text-blue-600">
                                Planner
                            </span>
                        </h1>

                        <p className="text-xs text-slate-500">
                            Work Management
                        </p>
                    </div>
                </div>
            </div>

            {/* Menu */}
            <nav className="flex-1 space-y-2 overflow-y-auto px-4 py-5">
                <p className="px-3 pb-2 text-xs font-semibold uppercase tracking-wider text-slate-400">
                    Navigation
                </p>

                {navItems.map((item) => (
                    <NavLink
                        key={item.to}
                        to={item.to}
                        end={item.to === "/"}
                        className={navClass}
                    >
                        {item.icon}

                        <span className="flex flex-1 items-center justify-between">
                            <span>{item.label}</span>

                            {item.badge && (
                                <span className="ml-2 rounded-full bg-amber-100 px-2 py-0.5 text-[10px] font-semibold text-amber-700 whitespace-nowrap">
                                    {item.badge}
                                </span>
                            )}
                        </span>
                    </NavLink>
                ))}
            </nav>

            {/* User */}
            <div className="border-t border-slate-200 p-4">
                <div className="rounded-2xl bg-slate-50 p-3">
                    <div className="flex items-center gap-3">
                        <div className="flex h-11 w-11 items-center justify-center rounded-full bg-blue-100 text-sm font-bold text-blue-700">
                            {getInitials(
                                user?.displayName
                            )}
                        </div>

                        <div className="min-w-0 flex-1">
                            <p className="truncate text-sm font-semibold text-slate-800">
                                {user?.displayName ||
                                    "Guest"}
                            </p>

                            <p className="truncate text-xs text-slate-500">
                                {user?.email ||
                                    "No Email"}
                            </p>
                        </div>

                        <button
                            onClick={logout}
                            title="Logout"
                            className="rounded-xl p-2 text-slate-500 transition hover:bg-red-50 hover:text-red-600"
                        >
                            <svg
                                className="h-5 w-5"
                                viewBox="0 0 24 24"
                                fill="none"
                                stroke="currentColor"
                                strokeWidth="2"
                            >
                                <path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4" />
                                <polyline points="16 17 21 12 16 7" />
                                <line
                                    x1="21"
                                    y1="12"
                                    x2="9"
                                    y2="12"
                                />
                            </svg>
                        </button>
                    </div>
                </div>
            </div>
        </aside>
    );
};

export default Sidebar;