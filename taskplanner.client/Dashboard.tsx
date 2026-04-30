import React, { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import {
    ResponsiveContainer,
    BarChart,
    Bar,
    PieChart,
    Pie,
    Cell,
    XAxis,
    YAxis,
    Tooltip,
    CartesianGrid,
    AreaChart,
    Area,
} from "recharts";

import { getDashboardStats, getUsers } from "../../services/api";
import type { DashboardStats, LdapUser } from "../../types";

const priorityColors: Record<string, string> = {
    Low: "#94a3b8",
    Medium: "#f59e0b",
    High: "#ef4444",
    Critical: "#8b5cf6",
};

const statusColors: Record<string, string> = {
    Pending: "#94a3b8",
    InProgress: "#3b82f6",
    Delegated: "#f97316",
    Completed: "#22c55e",
    Overdue: "#ef4444",
    Cancelled: "#cbd5e1",
};

const Dashboard: React.FC = () => {
    const navigate = useNavigate();

    const [stats, setStats] = useState<DashboardStats | null>(null);
    const [users, setUsers] = useState<LdapUser[]>([]);
    const [filterUid, setFilterUid] = useState("");
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        getUsers().then(setUsers).catch(() => { });
    }, []);

    useEffect(() => {
        setLoading(true);

        getDashboardStats(filterUid || undefined)
            .then(setStats)
            .finally(() => setLoading(false));
    }, [filterUid]);

    if (loading || !stats) {
        return (
            <div className="rounded-2xl bg-white p-10 text-center shadow-sm">
                <div className="mx-auto mb-4 h-10 w-10 animate-spin rounded-full border-4 border-slate-200 border-t-blue-600" />
                <p className="text-sm text-slate-500">Loading dashboard...</p>
            </div>
        );
    }

    return (
        <div className="space-y-6">
            {/* Header */}
            <div className="flex flex-col gap-4 rounded-2xl bg-white p-6 shadow-sm lg:flex-row lg:items-center lg:justify-between">
                <div>
                    <h1 className="text-2xl font-bold text-slate-900">Dashboard</h1>
                    <p className="mt-1 text-sm text-slate-500">
                        Overview of tasks, priorities and team performance
                    </p>
                </div>

                <div className="flex flex-col gap-3 sm:flex-row">
                    <select
                        value={filterUid}
                        onChange={(e) => setFilterUid(e.target.value)}
                        className="rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-sm outline-none focus:border-blue-500"
                    >
                        <option value="">All Assignees</option>
                        {users.map((u) => (
                            <option key={u.uid} value={u.uid}>
                                {u.displayName}
                            </option>
                        ))}
                    </select>

                    <button
                        onClick={() => navigate("/tasks/new")}
                        className="rounded-xl bg-blue-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-blue-700"
                    >
                        + New Task
                    </button>
                </div>
            </div>

            {/* KPI */}
            <div className="grid gap-5 sm:grid-cols-2 xl:grid-cols-4">
                <Card title="Pending Tasks" value={stats.totalPending} color="blue" />
                <Card title="Overdue" value={stats.totalOverdue} color="red" />
                <Card title="Due This Week" value={stats.dueThisWeek} color="amber" />
                <Card title="Completed" value={stats.completedThisMonth} color="green" />
            </div>

            {/* Charts */}
            <div className="grid gap-6 xl:grid-cols-2">
                {/* Priority */}
                <div className="rounded-2xl bg-white p-6 shadow-sm">
                    <h3 className="mb-5 text-sm font-semibold text-slate-700">
                        Tasks by Priority
                    </h3>

                    <ResponsiveContainer width="100%" height={260}>
                        <BarChart data={stats.byPriority}>
                            <CartesianGrid strokeDasharray="3 3" />
                            <XAxis dataKey="priority" />
                            <YAxis />
                            <Tooltip />
                            <Bar dataKey="count" radius={[8, 8, 0, 0]}>
                                {stats.byPriority.map((item, i) => (
                                    <Cell
                                        key={i}
                                        fill={priorityColors[item.priority] || "#94a3b8"}
                                    />
                                ))}
                            </Bar>
                        </BarChart>
                    </ResponsiveContainer>
                </div>

                {/* Status */}
                <div className="rounded-2xl bg-white p-6 shadow-sm">
                    <h3 className="mb-5 text-sm font-semibold text-slate-700">
                        Status Breakdown
                    </h3>

                    <div className="grid items-center gap-4 md:grid-cols-2">
                        <ResponsiveContainer width="100%" height={240}>
                            <PieChart>
                                <Pie
                                    data={stats.byStatus}
                                    dataKey="count"
                                    nameKey="status"
                                    innerRadius={60}
                                    outerRadius={90}
                                >
                                    {stats.byStatus.map((item, i) => (
                                        <Cell
                                            key={i}
                                            fill={statusColors[item.status] || "#94a3b8"}
                                        />
                                    ))}
                                </Pie>
                                <Tooltip />
                            </PieChart>
                        </ResponsiveContainer>

                        <div className="space-y-3">
                            {stats.byStatus.map((item, i) => (
                                <div
                                    key={i}
                                    className="flex items-center justify-between rounded-xl bg-slate-50 px-4 py-3"
                                >
                                    <div className="flex items-center gap-3">
                                        <span
                                            className="h-3 w-3 rounded-full"
                                            style={{
                                                backgroundColor:
                                                    statusColors[item.status] || "#94a3b8",
                                            }}
                                        />
                                        <span className="text-sm text-slate-700">
                                            {item.status}
                                        </span>
                                    </div>

                                    <span className="text-sm font-semibold text-slate-900">
                                        {item.count}
                                    </span>
                                </div>
                            ))}
                        </div>
                    </div>
                </div>
            </div>

            {/* Bottom */}
            <div className="grid gap-6 xl:grid-cols-3">
                {/* Trend */}
                <div className="rounded-2xl bg-white p-6 shadow-sm xl:col-span-2">
                    <h3 className="mb-5 text-sm font-semibold text-slate-700">
                        Weekly Trend
                    </h3>

                    <ResponsiveContainer width="100%" height={280}>
                        <AreaChart data={stats.weeklyCompletion}>
                            <defs>
                                <linearGradient id="created" x1="0" y1="0" x2="0" y2="1">
                                    <stop offset="5%" stopColor="#3b82f6" stopOpacity={0.3} />
                                    <stop offset="95%" stopColor="#3b82f6" stopOpacity={0} />
                                </linearGradient>

                                <linearGradient id="completed" x1="0" y1="0" x2="0" y2="1">
                                    <stop offset="5%" stopColor="#22c55e" stopOpacity={0.3} />
                                    <stop offset="95%" stopColor="#22c55e" stopOpacity={0} />
                                </linearGradient>
                            </defs>

                            <CartesianGrid strokeDasharray="3 3" />
                            <XAxis dataKey="week" />
                            <YAxis />
                            <Tooltip />

                            <Area
                                type="monotone"
                                dataKey="created"
                                stroke="#3b82f6"
                                fill="url(#created)"
                            />

                            <Area
                                type="monotone"
                                dataKey="completed"
                                stroke="#22c55e"
                                fill="url(#completed)"
                            />
                        </AreaChart>
                    </ResponsiveContainer>
                </div>

                {/* Summary */}
                <div className="space-y-6">
                    <MiniCard title="Due Next Week" value={stats.dueNextWeek} />
                    <MiniCard title="Total Tasks" value={stats.totalTasks} />
                </div>
            </div>
        </div>
    );
};

const Card = ({
    title,
    value,
    color,
}: {
    title: string;
    value: number;
    color: string;
}) => {
    const styles: Record<string, string> = {
        blue: "bg-blue-50 text-blue-700",
        red: "bg-red-50 text-red-700",
        amber: "bg-amber-50 text-amber-700",
        green: "bg-green-50 text-green-700",
    };

    return (
        <div className="rounded-2xl bg-white p-5 shadow-sm">
            <p className="text-sm text-slate-500">{title}</p>
            <div
                className={`mt-4 inline-flex rounded-xl px-4 py-2 text-2xl font-bold ${styles[color]}`}
            >
                {value}
            </div>
        </div>
    );
};

const MiniCard = ({
    title,
    value,
}: {
    title: string;
    value: number;
}) => (
    <div className="rounded-2xl bg-white p-6 shadow-sm">
        <p className="text-sm text-slate-500">{title}</p>
        <h3 className="mt-3 text-3xl font-bold text-slate-900">{value}</h3>
    </div>
);

export default Dashboard;