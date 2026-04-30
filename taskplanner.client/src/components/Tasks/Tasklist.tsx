import React, {
    useEffect,
    useState,
    useCallback,
} from "react";
import { useNavigate } from "react-router-dom";
import { format } from "date-fns";

import {
    TaskFilter,
    TaskListResponse,
    TaskPriority,
    TaskStatus,
    LdapUser,
    DEPARTMENTS,
} from "../../types";

import {
    getTasks,
    getUsers,
    getWatchingTasks,
} from "../../services/api";

const priorityColors: Record<
    string,
    string
> = {
    Low: "bg-slate-100 text-slate-700",
    Medium:
        "bg-yellow-100 text-yellow-700",
    High:
        "bg-orange-100 text-orange-700",
    Critical:
        "bg-red-100 text-red-700",
};

const statusColors: Record<
    string,
    string
> = {
    Pending:
        "bg-slate-100 text-slate-700",
    InProgress:
        "bg-blue-100 text-blue-700",
    Delegated:
        "bg-purple-100 text-purple-700",
    Completed:
        "bg-green-100 text-green-700",
    Overdue:
        "bg-red-100 text-red-700",
    Cancelled:
        "bg-gray-100 text-gray-500",
};

const tabs = [
    "All",
    "Assigned",
    "Watching",
];

const TaskList: React.FC = () => {
    const navigate =
        useNavigate();

    const [data, setData] =
        useState<TaskListResponse | null>(
            null
        );

    const [users, setUsers] =
        useState<LdapUser[]>([]);

    const [loading, setLoading] =
        useState(true);

    const [activeTab, setActiveTab] =
        useState("All");

    const [
        assigneeSearch,
        setAssigneeSearch,
    ] = useState("");

    const [
        showUserDropdown,
        setShowUserDropdown,
    ] = useState(false);

    const [
        searchUsers,
        setSearchUsers,
    ] = useState<LdapUser[]>([]);

    const [filter, setFilter] =
        useState<TaskFilter>({
            page: 1,
            pageSize: 20,
        });

    const setF = (
        patch: Partial<TaskFilter>
    ) =>
        setFilter((prev) => ({
            ...prev,
            ...patch,
            page: 1,
        }));

    const loadData =
        useCallback(async () => {
            setLoading(true);

            try {
                const userList =
                    await getUsers();

                setUsers(userList);

                if (
                    activeTab ===
                    "Watching"
                ) {
                    const rows =
                        await getWatchingTasks();

                    setData({
                        tasks: rows,
                        totalCount:
                            rows.length,
                        pendingCount:
                            rows.filter(
                                (
                                    x: any
                                ) =>
                                    x.status ===
                                    "Pending"
                            ).length,
                        overdueCount:
                            rows.filter(
                                (
                                    x: any
                                ) =>
                                    x.isOverdue
                            ).length,
                        completedThisMonthCount:
                            rows.filter(
                                (
                                    x: any
                                ) =>
                                    x.status ===
                                    "Completed"
                            ).length,
                        dueThisWeekCount:
                            0,
                        inProgressCount:
                            rows.filter(
                                (
                                    x: any
                                ) =>
                                    x.status ===
                                    "InProgress"
                            ).length,
                    });
                } else {
                    const f = {
                        ...filter
                    };

                    if (activeTab === "Assigned") {
                        f.view = "assigned";
                    } else {
                        f.view = "all";
                    }

                    const res =
                        await getTasks(f);

                    setData(res);
                }
            } finally {
                setLoading(false);
            }
        }, [
            filter,
            activeTab,
        ]);

    useEffect(() => {
        loadData();
    }, [loadData]);

    useEffect(() => {
        const timer =
            setTimeout(
                async () => {
                    if (
                        !assigneeSearch.trim()
                    ) {
                        setSearchUsers(
                            []
                        );
                        return;
                    }

                    const res =
                        await getUsers(
                            assigneeSearch
                        );

                    setSearchUsers(
                        res ||
                        []
                    );
                },
                300
            );

        return () =>
            clearTimeout(timer);
    }, [assigneeSearch]);

    const totalPages = data
        ? Math.ceil(
            data.totalCount /
            (filter.pageSize ??
                20)
        )
        : 1;

    return (
        <div className="min-h-screen bg-slate-50 p-6">
            <div className="mx-auto max-w-7xl space-y-6">
                {/* Header */}
                <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
                    <div>
                        <h1 className="text-3xl font-bold text-slate-900">
                            Task
                            Dashboard
                        </h1>

                        <p className="mt-1 text-sm text-slate-500">
                            Manage,
                            track,
                            delegate
                            and
                            monitor
                            work
                            across
                            teams
                        </p>
                    </div>

                    <button
                        onClick={() =>
                            navigate(
                                "/tasks/new"
                            )
                        }
                        className="rounded-2xl bg-blue-600 px-5 py-3 text-sm font-semibold text-white shadow hover:bg-blue-700"
                    >
                        +
                        New
                        Task
                    </button>
                </div>

                {/* Tabs */}
                <div className="flex flex-wrap gap-3">
                    {tabs.map(
                        (
                            tab
                        ) => (
                            <button
                                key={
                                    tab
                                }
                                onClick={() =>
                                    setActiveTab(
                                        tab
                                    )
                                }
                                className={`rounded-2xl px-5 py-2 text-sm font-semibold transition ${activeTab ===
                                        tab
                                        ? "bg-blue-600 text-white shadow"
                                        : "border border-slate-200 bg-white text-slate-700 hover:bg-slate-100"
                                    }`}
                            >
                                {
                                    tab
                                }
                            </button>
                        )
                    )}
                </div>

                {/* KPI */}
                {data && (
                    <div className="grid grid-cols-2 gap-4 lg:grid-cols-5">
                        <KpiCard
                            title="Total"
                            value={
                                data.totalCount
                            }
                            color="text-slate-800"
                        />
                        <KpiCard
                            title="Pending"
                            value={
                                data.pendingCount
                            }
                            color="text-yellow-600"
                        />
                        <KpiCard
                            title="In Progress"
                            value={
                                data.inProgressCount
                            }
                            color="text-blue-600"
                        />
                        <KpiCard
                            title="Overdue"
                            value={
                                data.overdueCount
                            }
                            color="text-red-600"
                        />
                        <KpiCard
                            title="Completed"
                            value={
                                data.completedThisMonthCount
                            }
                            color="text-green-600"
                        />
                    </div>
                )}

                {/* Filters */}
                <div className="rounded-3xl border bg-white p-5 shadow-sm">
                    <div className="grid gap-3 md:grid-cols-5">
                        <input
                            placeholder="Search tasks..."
                            value={
                                filter.searchText ||
                                ""
                            }
                            onChange={(
                                e
                            ) =>
                                setF(
                                    {
                                        searchText:
                                            e
                                                .target
                                                .value,
                                    }
                                )
                            }
                            className="rounded-xl border px-4 py-2 text-sm"
                        />

                        <select
                            value={
                                filter.priority ||
                                ""
                            }
                            onChange={(
                                e
                            ) =>
                                setF(
                                    {
                                        priority:
                                            (e
                                                .target
                                                .value as TaskPriority) ||
                                            undefined,
                                    }
                                )
                            }
                            className="rounded-xl border px-4 py-2 text-sm"
                        >
                            <option value="">
                                Priority
                            </option>
                            {[
                                "Low",
                                "Medium",
                                "High",
                                "Critical",
                            ].map(
                                (
                                    x
                                ) => (
                                    <option
                                        key={
                                            x
                                        }
                                    >
                                        {
                                            x
                                        }
                                    </option>
                                )
                            )}
                        </select>

                        <select
                            value={
                                filter.status ||
                                ""
                            }
                            onChange={(
                                e
                            ) =>
                                setF(
                                    {
                                        status:
                                            (e
                                                .target
                                                .value as TaskStatus) ||
                                            undefined,
                                    }
                                )
                            }
                            className="rounded-xl border px-4 py-2 text-sm"
                        >
                            <option value="">
                                Status
                            </option>
                            {[
                                "Pending",
                                "InProgress",
                                "Delegated",
                                "Completed",
                                "Cancelled",
                            ].map(
                                (
                                    x
                                ) => (
                                    <option
                                        key={
                                            x
                                        }
                                    >
                                        {
                                            x
                                        }
                                    </option>
                                )
                            )}
                        </select>

                        <select
                            value={
                                filter.department ||
                                ""
                            }
                            onChange={(
                                e
                            ) =>
                                setF(
                                    {
                                        department:
                                            e
                                                .target
                                                .value ||
                                            undefined,
                                    }
                                )
                            }
                            className="rounded-xl border px-4 py-2 text-sm"
                        >
                            <option value="">
                                Department
                            </option>

                            {DEPARTMENTS.map(
                                (
                                    d
                                ) => (
                                    <option
                                        key={
                                            d
                                        }
                                    >
                                        {
                                            d
                                        }
                                    </option>
                                )
                            )}
                        </select>

                        <button
                            onClick={() =>
                                setFilter(
                                    {
                                        page: 1,
                                        pageSize: 20,
                                    }
                                )
                            }
                            className="rounded-xl border px-4 py-2 text-sm font-medium hover:bg-slate-50"
                        >
                            Reset
                        </button>
                    </div>
                </div>

                {/* Table */}
                <div className="overflow-hidden rounded-3xl border bg-white shadow-sm">
                    {loading ? (
                        <div className="p-14 text-center text-slate-500">
                            Loading
                            tasks...
                        </div>
                    ) : (
                        <div className="overflow-auto">
                            <table className="w-full text-sm">
                                <thead className="bg-slate-100 text-xs uppercase text-slate-500">
                                    <tr>
                                        <th className="px-5 py-4 text-left">
                                            Task
                                        </th>
                                        <th className="px-5 py-4 text-left">
                                            Priority
                                        </th>
                                        <th className="px-5 py-4 text-left">
                                            Assignee
                                        </th>
                                        <th className="px-5 py-4 text-left">
                                            Deadline
                                        </th>
                                        <th className="px-5 py-4 text-left">
                                            Status
                                        </th>
                                    </tr>
                                </thead>

                                <tbody>
                                    {data?.tasks.map(
                                        (
                                            task
                                        ) => (
                                            <tr
                                                key={
                                                    task.taskId
                                                }
                                                onClick={() =>
                                                    navigate(
                                                        `/tasks/${task.taskId}`
                                                    )
                                                }
                                                className="cursor-pointer border-t hover:bg-slate-50"
                                            >
                                                <td className="px-5 py-4">
                                                    <div>
                                                        <p className="font-semibold text-slate-800">
                                                            {
                                                                task.title
                                                            }
                                                        </p>

                                                        <p className="max-w-xs truncate text-xs text-slate-500">
                                                            {
                                                                task.description
                                                            }
                                                        </p>
                                                    </div>
                                                </td>

                                                <td className="px-5 py-4">
                                                    <span
                                                        className={`rounded-full px-3 py-1 text-xs font-semibold ${priorityColors[
                                                            task.priority
                                                            ]
                                                            }`}
                                                    >
                                                        {
                                                            task.priorityLabel
                                                        }
                                                    </span>
                                                </td>

                                                <td className="px-5 py-4">
                                                    {
                                                        task.displayAssigneeName
                                                    }
                                                </td>

                                                <td className="px-5 py-4">
                                                    {format(
                                                        new Date(
                                                            task.deadline
                                                        ),
                                                        "dd MMM yyyy"
                                                    )}
                                                </td>

                                                <td className="px-5 py-4">
                                                    <span
                                                        className={`rounded-full px-3 py-1 text-xs font-semibold ${statusColors[
                                                            task.status
                                                            ]
                                                            }`}
                                                    >
                                                        {
                                                            task.statusLabel
                                                        }
                                                    </span>
                                                </td>
                                            </tr>
                                        )
                                    )}
                                </tbody>
                            </table>
                        </div>
                    )}

                    {/* Pagination */}
                    {data &&
                        activeTab !==
                        "Watching" && (
                            <div className="flex items-center justify-between border-t p-5">
                                <p className="text-sm text-slate-500">
                                    Page{" "}
                                    {
                                        filter.page
                                    }{" "}
                                    of{" "}
                                    {
                                        totalPages
                                    }
                                </p>

                                <div className="flex gap-2">
                                    <button
                                        disabled={
                                            (filter.page ??
                                                1) <=
                                            1
                                        }
                                        onClick={() =>
                                            setFilter(
                                                (
                                                    prev
                                                ) => ({
                                                    ...prev,
                                                    page:
                                                        (prev.page ??
                                                            1) -
                                                        1,
                                                })
                                            )
                                        }
                                        className="rounded-xl border px-4 py-2 disabled:opacity-40"
                                    >
                                        Prev
                                    </button>

                                    <button
                                        disabled={
                                            (filter.page ??
                                                1) >=
                                            totalPages
                                        }
                                        onClick={() =>
                                            setFilter(
                                                (
                                                    prev
                                                ) => ({
                                                    ...prev,
                                                    page:
                                                        (prev.page ??
                                                            1) +
                                                        1,
                                                })
                                            )
                                        }
                                        className="rounded-xl border px-4 py-2 disabled:opacity-40"
                                    >
                                        Next
                                    </button>
                                </div>
                            </div>
                        )}
                </div>
            </div>
        </div>
    );
};

const KpiCard = ({
    title,
    value,
    color,
}: any) => (
    <div className="rounded-3xl border bg-white p-5 shadow-sm">
        <p className="text-sm text-slate-500">
            {title}
        </p>
        <h3
            className={`mt-2 text-3xl font-bold ${color}`}
        >
            {value}
        </h3>
    </div>
);

export default TaskList;