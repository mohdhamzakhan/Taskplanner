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
    Legend,
    RadarChart,
    PolarGrid,
    PolarAngleAxis,
    PolarRadiusAxis,
    Radar
} from "recharts";

import { getDashboardStats, getUsers, getTasks } from "../../services/api";
import type { DashboardStats, LdapUser } from "../../types";

const priorityColors: Record<string, string> = {
    Low: "#94a3b8",
    Medium: "#f59e0b",
    High: "#ef4444",
    Critical: "#8b5cf6",
};

const statusColors: Record<string, string> = {
    Pending: "#cbd5e1",
    InProgress: "#3b82f6",
    Delegated: "#f97316",
    Completed: "#22c55e",
    Overdue: "#ef4444",
    Cancelled: "#94a3b8",
};

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8', '#ec4899', '#14b8a6'];

const Dashboard: React.FC = () => {
    const navigate = useNavigate();

    const [stats, setStats] = useState<DashboardStats | null>(null);
    const [users, setUsers] = useState<LdapUser[]>([]);
    const [filterUid, setFilterUid] = useState("");
    const [loading, setLoading] = useState(true);

    const [selectedCard, setSelectedCard] = useState<string | null>(null);
    const [taskRows, setTaskRows] = useState<any[]>([]);
    const [taskLoading, setTaskLoading] = useState(false);

    const [showCompletedDueWeek, setShowCompletedDueWeek] = useState(false);
    const [searchUser, setSearchUser] = useState("");
    const [showDropdown, setShowDropdown] = useState(false);

    useEffect(() => {
        getUsers().then(setUsers).catch(() => { });
    }, []);

    useEffect(() => {
        setLoading(true);
        getDashboardStats(filterUid || undefined)
            .then(setStats)
            .finally(() => setLoading(false));
    }, [filterUid]);

    useEffect(() => {
        if (!searchUser.trim()) return;

        const timer = setTimeout(async () => {
            const res = await getUsers(searchUser);
            setUsers(res);
        }, 300);

        return () => clearTimeout(timer);
    }, [searchUser]);

    const loadCardTasks = async (type: string, includeCompletedDueWeek = false) => {
        setSelectedCard(type);
        setTaskLoading(true);

        try {
            const filter: any = { page: 1, pageSize: 50, view: "mine" };
            if (filterUid) filter.assigneeLdapUid = filterUid;

            if (type === "Pending") filter.status = "Pending";
            if (type === "In Progress") {
                filter.status = "InProgress";
                filter.excludeOverdue = true;
            }
            if (type === "Overdue") filter.isOverdue = true;
            if (type === "Completed") filter.status = "Completed";
            if (type === "Delegated") filter.status = "Delegated";

            if (type === "Due This Week") {
                filter.datePreset = "thisweek";
                if (!includeCompletedDueWeek) {
                    filter.excludeCompleted = true;   // hidden by default
                }
            }

            if (type === "Due Next Week") {
                filter.datePreset = "nextweek";
                if (!includeCompletedDueWeek) {
                    filter.excludeCompleted = true;
                }
            }

            const res = await getTasks(filter);
            setTaskRows(res.tasks || []);
        } finally {
            setTaskLoading(false);
        }
    };

    const toggleCompletedDueWeek = async () => {
        const next = !showCompletedDueWeek;
        setShowCompletedDueWeek(next);
        await loadCardTasks(selectedCard!, next);  // pass current card type
    };

    const openCard = async (type: string) => {
        setShowCompletedDueWeek(false);  // always reset on open
        await loadCardTasks(type, false);
    };

    if (loading || !stats) {
        return (
            <div className="flex min-h-[60vh] items-center justify-center rounded-2xl bg-white p-10 shadow-sm">
                <div className="text-center">
                    <div className="mx-auto mb-4 h-12 w-12 animate-spin rounded-full border-4 border-slate-200 border-t-blue-600" />
                    <p className="text-sm font-medium text-slate-500">Compiling your workspace...</p>
                </div>
            </div>
        );
    }

    return (
        <div className="space-y-6 pb-10">
            {/* Header Section */}
            <div className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
                    <div>
                        <h1 className="text-3xl font-bold text-slate-900">Dashboard</h1>
                        <p className="mt-1 text-sm text-slate-500">
                            Comprehensive overview of tasks, priorities, and team performance.
                        </p>
                    </div>

                    <div className="flex flex-col gap-3 sm:flex-row sm:items-center">
                        <div className="relative w-full sm:w-72">
                            <input
                                type="text"
                                placeholder="Filter by assignee..."
                                value={searchUser}
                                onChange={(e) => {
                                    setSearchUser(e.target.value);
                                    setShowDropdown(true);
                                }}
                                className="w-full rounded-xl border border-slate-300 bg-slate-50 px-4 py-2.5 pr-10 text-sm outline-none transition-colors focus:border-blue-500 focus:bg-white"
                            />
                            <svg className="absolute right-3 top-3.5 h-4 w-4 text-slate-400" fill="none" stroke="currentColor" strokeWidth="2" viewBox="0 0 24 24">
                                <path strokeLinecap="round" strokeLinejoin="round" d="m21 21-4.35-4.35M10.5 18a7.5 7.5 0 1 1 0-15 7.5 7.5 0 0 1 0 15Z" />
                            </svg>

                            {showDropdown && searchUser && (
                                <div className="absolute z-50 mt-2 max-h-64 w-full overflow-auto rounded-xl border border-slate-200 bg-white shadow-xl">
                                    <button
                                        type="button"
                                        onClick={() => {
                                            setFilterUid("");
                                            setSearchUser("");
                                            setShowDropdown(false);
                                        }}
                                        className="block w-full border-b px-4 py-3 text-left text-sm font-medium text-slate-700 hover:bg-slate-50"
                                    >
                                        My Tasks
                                    </button>
                                    {users.filter((u) => u.displayName.toLowerCase().includes(searchUser.toLowerCase())).map((u) => (
                                        <button
                                            key={u.uid}
                                            type="button"
                                            onClick={() => {
                                                setFilterUid(u.uid);
                                                setSearchUser(u.displayName);
                                                setShowDropdown(false);
                                            }}
                                            className="block w-full px-4 py-3 text-left text-sm hover:bg-slate-50"
                                        >
                                            {u.displayName}
                                        </button>
                                    ))}
                                </div>
                            )}
                        </div>

                        <button
                            onClick={() => navigate("/tasks/new")}
                            className="rounded-xl bg-blue-600 px-6 py-2.5 text-sm font-semibold text-white shadow-sm hover:bg-blue-700 hover:shadow"
                        >
                            + New Task
                        </button>
                    </div>
                </div>
            </div>

            {/* KPI Cards */}
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
                {/* Total Tasks */}
                <div className="rounded-3xl border border-slate-200 bg-white p-5 shadow-sm">
                    <p className="text-sm font-medium text-slate-500">Total Tasks</p>
                    <div className="mt-4 text-3xl font-bold text-slate-900">{stats.totalTasks || 0}</div>
                    <p className="mt-2 text-xs text-slate-400">All time records</p>
                </div>

                {/* Clickable Cards */}
                <KpiCard
                    title="Pending"
                    value={stats.totalPending}
                    color="slate"
                    onClick={() => openCard("Pending")}
                />
                <KpiCard
                    title="In Progress"
                    value={stats.inProgress || 0}
                    color="blue"
                    onClick={() => openCard("In Progress")}
                />
                <KpiCard
                    title="Due This Week"
                    value={stats.dueThisWeek}
                    color="amber"
                    onClick={() => openCard("Due This Week")}
                />
                <KpiCard
                    title="Due Next Week"
                    value={stats.dueNextWeek}
                    color="purple"
                    onClick={() => openCard("Due Next Week")}
                />
                <KpiCard title="Delegated" color="purple"
                    value={stats.byStatus.find(s => s.status === "Delegated")?.count ?? 0}
                    onClick={() => openCard("Delegated")} />

                <KpiCard
                    title="Completed"          // change label if you want "All Completed"
                    value={stats.completedThisMonth}   // this now means all completed
                    color="green"
                    onClick={() => openCard("Completed")}
                />

                <KpiCard
                    title="Overdue"
                    value={stats.totalOverdue}
                    color="red"
                    onClick={() => openCard("Overdue")}
                />
            </div>

            {/* Expanded Table Section */}
            {selectedCard && (
                <div className="animate-in fade-in slide-in-from-top-4 rounded-3xl border border-slate-200 bg-white shadow-sm overflow-hidden duration-300">
                    <div className="border-b border-slate-100 px-6 py-5 flex flex-col gap-3 md:flex-row md:items-center md:justify-between bg-slate-50/50">
                        <div>
                            <h2 className="text-xl font-bold text-slate-900">{selectedCard} Tasks</h2>
                            <p className="text-sm text-slate-500">Viewing detailed breakdown</p>
                        </div>
                        <div className="flex items-center gap-2">
                            {(selectedCard === "Due This Week" || selectedCard === "Due Next Week") && (
                                <button
                                    onClick={toggleCompletedDueWeek}
                                    className="rounded-xl bg-white border border-slate-200 shadow-sm px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                                >
                                    {showCompletedDueWeek ? "Hide Completed" : "Show Completed"}
                                </button>
                            )}
                            <button
                                onClick={() => setSelectedCard(null)}
                                className="rounded-xl bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-800"
                            >
                                Close View
                            </button>
                        </div>
                    </div>

                    {taskLoading ? (
                        <div className="p-16 text-center text-slate-500 animate-pulse">Loading tasks...</div>
                    ) : taskRows.length === 0 ? (
                        <div className="p-16 text-center text-slate-500">No tasks found for this category.</div>
                    ) : (
                        <div className="overflow-x-auto">
                            <table className="w-full text-sm text-left">
                                <thead className="bg-white text-slate-500 border-b border-slate-100">
                                    <tr>
                                        <th className="px-6 py-4 font-semibold">Task</th>
                                        <th className="px-6 py-4 font-semibold">Priority</th>
                                        <th className="px-6 py-4 font-semibold">Assignee</th>
                                        <th className="px-6 py-4 font-semibold">Deadline</th>
                                        <th className="px-6 py-4 font-semibold">Status</th>
                                    </tr>
                                </thead>
                                <tbody className="divide-y divide-slate-100">
                                    {taskRows.map((task) => (
                                        <tr
                                            key={task.taskId}
                                            onClick={() => navigate(`/tasks/${task.taskId}`)}
                                            className="cursor-pointer bg-white hover:bg-slate-50 transition-colors"
                                        >
                                            <td className="px-6 py-4 font-medium text-slate-900">{task.title}</td>
                                            <td className="px-6 py-4">
                                                <span className="inline-flex items-center rounded-full px-2 py-1 text-xs font-medium ring-1 ring-inset" style={{ color: priorityColors[task.priorityLabel] || '#64748b', borderColor: priorityColors[task.priorityLabel] + '40', backgroundColor: priorityColors[task.priorityLabel] + '10' }}>
                                                    {task.priorityLabel}
                                                </span>
                                            </td>
                                            <td className="px-6 py-4 text-slate-600">{task.displayAssigneeName}</td>
                                            <td className="px-6 py-4 text-slate-600">{task.deadlineLabel || task.deadline}</td>
                                            <td className="px-6 py-4">
                                                <span className="inline-flex items-center rounded-full px-2 py-1 text-xs font-medium ring-1 ring-inset" style={{ color: statusColors[task.statusLabel] || '#64748b', borderColor: statusColors[task.statusLabel] + '40', backgroundColor: statusColors[task.statusLabel] + '10' }}>
                                                    {task.statusLabel}
                                                </span>
                                            </td>
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                    )}
                </div>
            )}

            {/* Middle Row Charts */}
            <div className="grid gap-6 lg:grid-cols-3">
                {/* Status Breakdown */}
                <div className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                    <h3 className="mb-2 text-base font-bold text-slate-900">Task Status</h3>
                    <p className="mb-6 text-xs text-slate-500">Distribution across all statuses</p>
                    <ResponsiveContainer width="100%" height={260}>
                        <PieChart>
                            <Pie data={stats.byStatus} dataKey="count" nameKey="status" cx="50%" cy="50%" innerRadius={60} outerRadius={85} paddingAngle={2}>
                                {stats.byStatus.map((item, i) => (
                                    <Cell key={i} fill={statusColors[item.status] || COLORS[i % COLORS.length]} />
                                ))}
                            </Pie>
                            <Tooltip contentStyle={{ borderRadius: '12px', border: 'none', boxShadow: '0 4px 6px -1px rgb(0 0 0 / 0.1)' }} />
                            <Legend verticalAlign="bottom" height={36} iconType="circle" />
                        </PieChart>
                    </ResponsiveContainer>
                </div>

                {/* Priority Breakdown */}
                <div className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                    <h3 className="mb-2 text-base font-bold text-slate-900">Priority Levels</h3>
                    <p className="mb-6 text-xs text-slate-500">Tasks categorized by urgency</p>
                    <ResponsiveContainer width="100%" height={260}>
                        <BarChart data={stats.byPriority} margin={{ top: 10, right: 10, left: -20, bottom: 0 }}>
                            <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#e2e8f0" />
                            <XAxis dataKey="priority" axisLine={false} tickLine={false} tick={{ fontSize: 12, fill: '#64748b' }} dy={10} />
                            <YAxis axisLine={false} tickLine={false} tick={{ fontSize: 12, fill: '#64748b' }} />
                            <Tooltip cursor={{ fill: '#f8fafc' }} contentStyle={{ borderRadius: '12px', border: 'none', boxShadow: '0 4px 6px -1px rgb(0 0 0 / 0.1)' }} />
                            <Bar dataKey="count" radius={[6, 6, 0, 0]} barSize={40}>
                                {stats.byPriority.map((item, i) => (
                                    <Cell key={i} fill={priorityColors[item.priority] || '#3b82f6'} />
                                ))}
                            </Bar>
                        </BarChart>
                    </ResponsiveContainer>
                </div>

                {/* Department Distribution (Requires updated backend DTO, falls back gracefully) */}
                <div className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                    <h3 className="mb-2 text-base font-bold text-slate-900">By Department</h3>
                    <p className="mb-6 text-xs text-slate-500">Workload across business units</p>
                    {stats.byDepartment && stats.byDepartment.length > 0 ? (
                        <ResponsiveContainer width="100%" height={260}>
                            <RadarChart cx="50%" cy="50%" outerRadius="70%" data={stats.byDepartment}>
                                <PolarGrid stroke="#e2e8f0" />
                                <PolarAngleAxis dataKey="department" tick={{ fill: '#64748b', fontSize: 11 }} />
                                <PolarRadiusAxis angle={30} domain={[0, 'auto']} tick={false} axisLine={false} />
                                <Radar name="Tasks" dataKey="count" stroke="#8b5cf6" fill="#8b5cf6" fillOpacity={0.4} />
                                <Tooltip contentStyle={{ borderRadius: '12px', border: 'none', boxShadow: '0 4px 6px -1px rgb(0 0 0 / 0.1)' }} />
                            </RadarChart>
                        </ResponsiveContainer>
                    ) : (
                        <div className="flex h-[260px] items-center justify-center text-sm text-slate-400">
                            No department data available
                        </div>
                    )}
                </div>
            </div>

            {/* Bottom Row: Trends & Upcoming */}
            <div className="grid gap-6 lg:grid-cols-3">
                <div className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm lg:col-span-2">
                    <div className="mb-6 flex items-center justify-between">
                        <div>
                            <h3 className="text-base font-bold text-slate-900">Performance Trend</h3>
                            <p className="text-xs text-slate-500">Created vs Completed tasks over the last weeks</p>
                        </div>
                    </div>
                    <ResponsiveContainer width="100%" height={300}>
                        <AreaChart data={stats.weeklyCompletion} margin={{ top: 10, right: 10, left: -20, bottom: 0 }}>
                            <defs>
                                <linearGradient id="colorCreated" x1="0" y1="0" x2="0" y2="1">
                                    <stop offset="5%" stopColor="#3b82f6" stopOpacity={0.3} />
                                    <stop offset="95%" stopColor="#3b82f6" stopOpacity={0} />
                                </linearGradient>
                                <linearGradient id="colorCompleted" x1="0" y1="0" x2="0" y2="1">
                                    <stop offset="5%" stopColor="#22c55e" stopOpacity={0.3} />
                                    <stop offset="95%" stopColor="#22c55e" stopOpacity={0} />
                                </linearGradient>
                            </defs>
                            <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#e2e8f0" />
                            <XAxis dataKey="week" axisLine={false} tickLine={false} tick={{ fontSize: 12, fill: '#64748b' }} dy={10} />
                            <YAxis axisLine={false} tickLine={false} tick={{ fontSize: 12, fill: '#64748b' }} />
                            <Tooltip contentStyle={{ borderRadius: '12px', border: 'none', boxShadow: '0 4px 6px -1px rgb(0 0 0 / 0.1)' }} />
                            <Legend verticalAlign="top" height={36} iconType="circle" wrapperStyle={{ fontSize: '12px' }} />
                            <Area type="monotone" name="New Tasks" dataKey="created" stroke="#3b82f6" strokeWidth={3} fillOpacity={1} fill="url(#colorCreated)" />
                            <Area type="monotone" name="Completed" dataKey="completed" stroke="#22c55e" strokeWidth={3} fillOpacity={1} fill="url(#colorCompleted)" />
                        </AreaChart>
                    </ResponsiveContainer>
                </div>

                <div className="flex flex-col gap-4">
                    {/* Additional stats & Upcoming */}
                    <div className="flex-1 rounded-3xl border border-slate-200 bg-gradient-to-br from-slate-900 to-slate-800 p-6 text-white shadow-sm">
                        <h3 className="text-sm font-medium text-slate-300">Due Next Week</h3>
                        <div className="mt-2 text-4xl font-bold">{stats.dueNextWeek}</div>
                        <p className="mt-2 text-xs text-slate-400">Tasks requiring attention soon</p>
                    </div>

                    <div className="flex-1 rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                        <h3 className="mb-4 text-base font-bold text-slate-900">Task Categories</h3>
                        {stats.byCategory && stats.byCategory.length > 0 ? (
                            <div className="space-y-4">
                                {stats.byCategory.slice(0, 4).map((cat: any, idx: number) => (
                                    <div key={idx}>
                                        <div className="mb-1 flex justify-between text-sm">
                                            <span className="font-medium text-slate-700">{cat.category}</span>
                                            <span className="text-slate-500">{cat.count}</span>
                                        </div>
                                        <div className="h-2 w-full overflow-hidden rounded-full bg-slate-100">
                                            <div
                                                className="h-full rounded-full"
                                                style={{ width: `${(cat.count / stats.totalTasks) * 100}%`, backgroundColor: COLORS[idx % COLORS.length] }}
                                            />
                                        </div>
                                    </div>
                                ))}
                            </div>
                        ) : (
                            <p className="text-sm text-slate-400">No category data available.</p>
                        )}
                    </div>
                </div>
            </div>
        </div>
    );
};

const KpiCard = ({ title, value, color, onClick }: any) => {
    const styles: any = {
        slate: "bg-slate-50 text-slate-700 hover:bg-slate-100 border-slate-200",
        blue: "bg-blue-50 text-blue-700 hover:bg-blue-100 border-blue-100",
        red: "bg-red-50 text-red-700 hover:bg-red-100 border-red-100",
        amber: "bg-amber-50 text-amber-700 hover:bg-amber-100 border-amber-100",
        green: "bg-green-50 text-green-700 hover:bg-green-100 border-green-100",
        purple: "bg-purple-50 text-purple-700 hover:bg-purple-100 border-purple-100",  // add this
    };

    return (
        <button
            onClick={onClick}
            className={`group relative flex flex-col items-start justify-between rounded-3xl border bg-white p-5 text-left shadow-sm transition-all hover:-translate-y-1 hover:shadow-md`}
        >
            <p className="text-sm font-medium text-slate-500">{title}</p>
            <div className={`mt-4 inline-flex items-center justify-center rounded-2xl px-4 py-2 text-2xl font-bold transition-colors ${styles[color]}`}>
                {value}
            </div>
            <div className="absolute right-5 top-5 opacity-0 transition-opacity group-hover:opacity-100">
                <svg className="h-5 w-5 text-slate-400" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M14 5l7 7m0 0l-7 7m7-7H3"></path></svg>
            </div>
        </button>
    );
};

export default Dashboard;