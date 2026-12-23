import React, { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { api } from "../../services/api";
import AssigneePicker from "../../Common/Assigneepicker";
import { DEPARTMENTS } from "../../types";
import WatcherPicker, { type WatcherRef } from "../../Common/WatcherPicker";

interface Cell { date: string; status: string; taskId: string | null; }
interface Row {
    activityId: string; title: string; frequency: string; assigneeLdapUid: string; assigneeName: string;
    isActive: boolean; canStop: boolean; cells: Cell[];
    watchers?: { uid: string; name: string }[];
    intervalCount?: number | null; intervalUnit?: string | null; months?: string | null;
    priority?: string; department?: string; category?: string; followUpDaysBefore?: number | null;
}

const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
const TONE: Record<string, string> = {
    Completed: "bg-green-600 text-white", Overdue: "bg-red-600 text-white",
    Pending: "bg-amber-200 text-amber-900", InProgress: "bg-blue-200 text-blue-900",
    Delegated: "bg-violet-200 text-violet-900", Cancelled: "bg-slate-200 text-slate-500 line-through",
    Planned: "border border-dashed border-slate-400 text-slate-500", NotCreated: "text-slate-400",
};
const FREQ_LABEL: Record<string, string> = {
    Monthly: "Monthly", BiMonthly: "Every 2 months", Quarterly: "Quarterly",
    HalfYearly: "Half yearly", Yearly: "Yearly",
};
const freqLabel = (r: Row) =>
    r.frequency === "Custom" ? `Every ${r.intervalCount} ${(r.intervalUnit ?? "").toLowerCase()}`
        : r.frequency === "SelectedMonths"
            ? (r.months ?? "").split(",").map(m => MONTHS[Number(m) - 1]).join(" ")
            : FREQ_LABEL[r.frequency] ?? r.frequency;

const empty = {
    title: "", frequency: "Monthly", firstDueDate: "", assigneeLdapUid: "", assigneeName: "",
    department: "", category: "", followUpDaysBefore: "", priority: "Medium",
    intervalCount: "1", intervalUnit: "Months", months: [] as number[],
    watchers: [] as WatcherRef[]
};
const box = "rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm";

const ActivityCalendar: React.FC = () => {
    const navigate = useNavigate();
    const [year, setYear] = useState(new Date().getFullYear());
    const [rows, setRows] = useState<Row[]>([]);
    const [form, setForm] = useState(empty);
    const [error, setError] = useState("");
    const [resume, setResume] = useState<{ row: Row; dates: string[] } | null>(null);

    const load = useCallback(async () => {
        setRows((await api.get<Row[]>(`/api/activities?year=${year}`)).data);
    }, [year]);

    useEffect(() => { load().catch(() => setError("Could not load the calendar")); }, [load]);

    const run = async (action: () => Promise<unknown>) => {
        setError("");
        try { await action(); await load(); }
        catch (e: any) { setError(e?.response?.data?.message || "Could not save"); }
    };

    const [statusFilter, setStatusFilter] = useState("");
    const [userFilter, setUserFilter] = useState("");
    const [deptFilter, setDeptFilter] = useState("");

    const [showStopped, setShowStopped] = useState(false);
    const stoppedCount = rows.filter(r => !r.isActive).length;
    const visibleRows = rows.filter(r => r.isActive || showStopped);

    const users = Array.from(new Map(visibleRows.map(r => [r.assigneeLdapUid, r.assigneeName])).entries())
        .sort((a, b) => a[1].localeCompare(b[1]));

    // Rows for the chosen user and department; the status filter then trims their cells
    const scoped = visibleRows.filter(r =>
        (!userFilter || r.assigneeLdapUid === userFilter) &&
        (!deptFilter || r.department === deptFilter));
    const [editingId, setEditingId] = useState<string | null>(null);
    const [applyOpen, setApplyOpen] = useState(true);

    const startEdit = (r: Row) => {
        setEditingId(r.activityId);
        setForm({
            ...empty,
            title: r.title, frequency: r.frequency,
            priority: r.priority ?? "Medium",
            department: r.department ?? "", category: r.category ?? "",
            followUpDaysBefore: r.followUpDaysBefore == null ? "" : String(r.followUpDaysBefore),
            assigneeLdapUid: r.assigneeLdapUid, assigneeName: r.assigneeName,
            watchers: r.watchers ?? [],
        });
        window.scrollTo({ top: 0, behavior: "smooth" });
    };

    const saveEdit = () => run(async () => {
        await api.put(`/api/activities/${editingId}`, {
            title: form.title, priority: form.priority,
            department: form.department, category: form.category,
            followUpDaysBefore: form.followUpDaysBefore === "" ? null : Number(form.followUpDaysBefore),
            assigneeLdapUid: form.assigneeLdapUid, assigneeName: form.assigneeName,
            watchers: form.watchers, applyToOpenTasks: applyOpen,
        });
        setEditingId(null);
        setForm(empty);
    });

    const startEarly = (activityId: string, date: string) => {
        if (!window.confirm(`Create the task due ${date} now?`)) return;
        run(() => api.post(`/api/activities/${activityId}/create?dueDate=${date}`));
    };
    const doResume = (id: string, createMissed: boolean) => {
        setResume(null);
        run(() => api.put(`/api/activities/${id}/resume?createMissed=${createMissed}`));
    };

    const askResume = async (row: Row) => {
        try {
            const { data } = await api.get<string[]>(`/api/activities/${row.activityId}/missed`);
            if (data.length === 0) doResume(row.activityId, false);
            else setResume({ row, dates: data });
        } catch {
            setError("Could not resume the activity");
        }
    };
    const cells = scoped.flatMap(r => r.cells);
    const shown = scoped
        .map(r => ({ ...r, cells: statusFilter ? r.cells.filter(c => c.status === statusFilter) : r.cells }))
        .filter(r => !statusFilter || r.cells.length > 0);

    const OPEN = ["Pending", "InProgress", "Delegated"];
    const perUser = users.map(([uid, name]) => {
        const mine = visibleRows.filter(r => r.assigneeLdapUid === uid).flatMap(r => r.cells);
        const count = (f: (s: string) => boolean) => mine.filter(c => f(c.status)).length;
        return {
            uid, name,
            completed: count(s => s === "Completed"),
            pending: count(s => OPEN.includes(s)),
            overdue: count(s => s === "Overdue"),
            planned: count(s => s === "Planned"),
        };
    });

    return (
        <div className="space-y-5">
            <div className="flex flex-wrap items-center justify-between gap-3">
                <h1 className="text-3xl font-bold text-slate-900">Activity Calendar</h1>
                <div className="flex items-center gap-3">
                    <button className={box} onClick={() => setYear(year - 1)}>Previous</button>
                    <strong>{year}</strong>
                    <button className={box} onClick={() => setYear(year + 1)}>Next</button>
                </div>
            </div>

            <div className="flex flex-wrap items-center gap-3">
                <select className={box} value={userFilter} aria-label="Filter by user"
                    onChange={e => setUserFilter(e.target.value)}>
                    <option value="">All users</option>
                    {users.map(([uid, name]) => <option key={uid} value={uid}>{name}</option>)}
                </select>
                <select className={box} value={deptFilter} aria-label="Filter by department"
                    onChange={e => setDeptFilter(e.target.value)}>
                    <option value="">All departments</option>
                    {DEPARTMENTS.map(d => <option key={d} value={d}>{d}</option>)}
                </select>
                <label className="flex items-center gap-2 text-sm text-slate-600">
                    <input type="checkbox" checked={showStopped}
                        onChange={e => setShowStopped(e.target.checked)} />
                    Show stopped activities ({stoppedCount})
                </label>
                {(statusFilter || userFilter || deptFilter) && (
                    <button className="text-sm text-blue-600"
                        onClick={() => { setStatusFilter(""); setUserFilter(""); setDeptFilter(""); }}>
                        Clear filters
                    </button>
                )}
            </div>

            <div className="flex flex-wrap gap-2 text-sm">
                {Object.keys(TONE).map(s => (
                    <button key={s} aria-pressed={statusFilter === s}
                        onClick={() => setStatusFilter(statusFilter === s ? "" : s)}
                        className={`rounded-full px-3 py-1 ${TONE[s]} ${statusFilter === s ? "ring-2 ring-slate-900" : ""}`}>
                        {s} {cells.filter(c => c.status === s).length}
                    </button>
                ))}
            </div>

            <div className="overflow-x-auto rounded-2xl border bg-white">
                <table className="w-full text-sm">
                    <thead className="bg-slate-100 text-slate-500">
                        <tr>
                            <th className="p-3 text-left">User ({year})</th>
                            <th className="p-3">Completed</th>
                            <th className="p-3">Pending</th>
                            <th className="p-3">Overdue</th>
                            <th className="p-3">Planned</th>
                        </tr>
                    </thead>
                    <tbody>
                        {perUser.map(u => (
                            <tr key={u.uid} className="border-t">
                                <td className="p-3">
                                    <button className="font-semibold hover:underline"
                                        onClick={() => setUserFilter(userFilter === u.uid ? "" : u.uid)}>
                                        {u.name}
                                    </button>
                                </td>
                                <td className="p-3 text-center text-green-700">{u.completed}</td>
                                <td className="p-3 text-center">{u.pending}</td>
                                <td className={`p-3 text-center ${u.overdue ? "font-bold text-red-600" : ""}`}>{u.overdue}</td>
                                <td className="p-3 text-center text-slate-500">{u.planned}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>

            <div className="space-y-3 rounded-2xl border bg-white p-4">
                <div className="flex flex-wrap gap-3">
                    <input className={`${box} flex-1`} placeholder="Activity name" value={form.title}
                        onChange={e => setForm({ ...form, title: e.target.value })} />
                    <select className={box} value={form.frequency} disabled={!!editingId}
                        onChange={e => setForm({ ...form, frequency: e.target.value })}>
                        <option value="Monthly">Monthly</option>
                        <option value="BiMonthly">Every 2 months</option>
                        <option value="Quarterly">Quarterly</option>
                        <option value="HalfYearly">Half yearly</option>
                        <option value="Yearly">Yearly</option>
                        <option value="Custom">Custom: every N weeks or months</option>
                        <option value="SelectedMonths">Selected months</option>
                    </select>
                    <label className="text-sm text-slate-500">First due date{" "}
                        <input type="date" className={box} value={form.firstDueDate} disabled={!!editingId}
                            onChange={e => setForm({ ...form, firstDueDate: e.target.value })} />
                    </label>
                </div>
                {!editingId && (form.frequency === "Custom" || form.frequency === "SelectedMonths") && (
                    <div className="flex flex-wrap items-center gap-2">
                        {form.frequency === "Custom" ? (
                            <>
                                <span className="text-sm text-slate-500">Every</span>
                                <input type="number" min={1} max={52} className={`${box} w-20`}
                                    value={form.intervalCount}
                                    onChange={e => setForm({ ...form, intervalCount: e.target.value })} />
                                <select className={box} value={form.intervalUnit}
                                    onChange={e => setForm({ ...form, intervalUnit: e.target.value })}>
                                    <option value="Weeks">weeks</option>
                                    <option value="Months">months</option>
                                </select>
                            </>
                        ) : (
                            <>
                                {MONTHS.map((m, k) => (
                                    <button type="button" key={m} aria-pressed={form.months.includes(k + 1)}
                                        onClick={() => setForm({
                                            ...form,
                                            months: form.months.includes(k + 1)
                                                ? form.months.filter(x => x !== k + 1) : [...form.months, k + 1],
                                        })}
                                        className={`rounded-lg px-3 py-1.5 text-sm ${form.months.includes(k + 1)
                                            ? "bg-blue-600 text-white" : "border border-slate-300 bg-white"}`}>
                                        {m}
                                    </button>
                                ))}
                                <p className="w-full text-xs text-slate-500">
                                    Tasks fall on the same day of the month as the first due date.
                                </p>
                            </>
                        )}
                    </div>
                )}
                <div className="flex flex-wrap gap-3">
                    <select className={box} value={form.priority} aria-label="Priority"
                        onChange={e => setForm({ ...form, priority: e.target.value })}>
                        {["Low", "Medium", "High", "Critical"].map(p => <option key={p} value={p}>{p} priority</option>)}
                    </select>
                    <select className={box} value={form.department}
                        onChange={e => setForm({ ...form, department: e.target.value })}>
                        <option value="">Department</option>
                        {DEPARTMENTS.map(d => <option key={d} value={d}>{d}</option>)}
                    </select>
                    <input className={`${box} flex-1`} placeholder="Category" maxLength={100}
                        value={form.category}
                        onChange={e => setForm({ ...form, category: e.target.value })} />
                    <label className="text-sm text-slate-500">Follow-up, days before due{" "}
                        <input type="number" min={0} max={365} className={`${box} w-24`}
                            value={form.followUpDaysBefore}
                            onChange={e => setForm({ ...form, followUpDaysBefore: e.target.value })} />
                    </label>
                </div>
                <AssigneePicker selectedUid={form.assigneeLdapUid} selectedName={form.assigneeName}
                    onChange={d => setForm(f => ({ ...f, assigneeLdapUid: d.uid || "", assigneeName: d.name || "" }))} />
                <div>
                    <p className="mb-1 text-sm text-slate-500">Watchers (added to every task this activity creates)</p>
                    <WatcherPicker selected={form.watchers}
                        onChange={w => setForm({ ...form, watchers: w })} />
                </div>
                {editingId && (
                    <div className="flex flex-wrap items-center gap-3">
                        <span className="text-sm font-semibold">Editing this activity. The schedule can't be changed; stop and re-add for that.</span>
                        <label className="flex items-center gap-2 text-sm text-slate-600">
                            <input type="checkbox" checked={applyOpen}
                                onChange={e => setApplyOpen(e.target.checked)} />
                            Also update open tasks already created
                        </label>
                        <button className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white"
                            onClick={saveEdit}>Save changes</button>
                        <button className={box} onClick={() => { setEditingId(null); setForm(empty); }}>Cancel</button>
                    </div>
                )}
                <button hidden={!!editingId} className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white"
                    onClick={() => run(async () => {
                        await api.post("/api/activities", {
                            ...form,
                            followUpDaysBefore: form.followUpDaysBefore === "" ? null : Number(form.followUpDaysBefore),
                            intervalCount: Number(form.intervalCount),
                            months: form.months.join(","),
                        }); setForm(empty);
                    })}>
                    Add activity
                </button>
                {error && <p className="text-sm text-red-600">{error}</p>}
            </div>

            <div className="overflow-x-auto rounded-2xl border bg-white">
                <table className="w-full text-sm">
                    <thead className="bg-slate-100 text-slate-500">
                        <tr>
                            <th className="p-3 text-left">Activity</th>
                            {MONTHS.map(m => <th key={m} className="p-2">{m}</th>)}
                        </tr>
                    </thead>
                    <tbody>
                        {shown.length === 0 && (
                            <tr><td colSpan={13} className="p-6 text-center text-slate-400">
                                Nothing matches these filters.
                            </td></tr>
                        )}
                        {shown.map(r => (
                            <tr key={r.activityId} className="border-t">
                                <td className="min-w-52 p-3">
                                    <p className="font-semibold">{r.title}</p>
                                    <p className="text-xs text-slate-500">{r.assigneeName}, {freqLabel(r)}</p>
                                    <p className="text-xs text-slate-400">
                                        {[r.priority, r.department, r.category,
                                        r.followUpDaysBefore != null && `follow-up ${r.followUpDaysBefore}d before`,
                                        r.watchers?.length ? `watchers: ${r.watchers.map(w => w.name).join(", ")}` : ""]
                                            .filter(Boolean).join(", ")}
                                    </p>
                                    {r.canStop && r.isActive && (
                                        <button className="mr-3 text-xs text-blue-600" onClick={() => startEdit(r)}>Edit</button>
                                    )}
                                    {!r.isActive ? (
                                        <>
                                            <span className="mr-3 text-xs text-slate-400">Stopped</span>
                                            {r.canStop && (
                                                <>
                                                    <button className="mr-3 text-xs text-blue-600" onClick={() => askResume(r)}>
                                                        Resume
                                                    </button>
                                                    <button className="text-xs text-red-600"
                                                        onClick={() => {
                                                            if (window.confirm(`Delete "${r.title}"? Its existing tasks will be kept.`))
                                                                run(() => api.delete(`/api/activities/${r.activityId}`));
                                                        }}>
                                                        Delete
                                                    </button>
                                                </>
                                            )}
                                        </>
                                    ) : r.canStop && (
                                        <button className="text-xs text-red-600"
                                            onClick={() => run(() => api.put(`/api/activities/${r.activityId}/stop`))}>
                                            Stop
                                        </button>
                                    )}
                                </td>
                                {MONTHS.map((m, i) => (
                                    <td key={m} className="p-1 text-center">
                                        {r.cells.filter(c => Number(c.date.slice(5, 7)) === i + 1).map(c => (
                                            <button key={c.date} disabled={!c.taskId && !(r.isActive && (c.status === "Planned" || c.status === "NotCreated"))}
                                                title={c.taskId ? c.status : "Click to create this task now"}
                                                onClick={() => c.taskId ? navigate(`/tasks/${c.taskId}`) : startEarly(r.activityId, c.date.slice(0, 10))}
                                                className={`h-9 w-9 rounded-lg font-semibold ${TONE[c.status]}`}>
                                                {Number(c.date.slice(8, 10))}
                                            </button>
                                        ))}
                                    </td>
                                ))}
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            {resume && (
                <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 p-4">
                    <div role="dialog" aria-modal="true" className="w-full max-w-md space-y-4 rounded-2xl bg-white p-6">
                        <h2 className="text-lg font-bold">Resume "{resume.row.title}"</h2>
                        <p className="text-sm text-slate-600">
                            {resume.dates.length} due date(s) were missed:
                        </p>
                        <p className="max-h-32 overflow-auto text-sm text-slate-500">
                            {resume.dates.map(d => d.slice(0, 10)).join(", ")}
                        </p>
                        <div className="flex flex-wrap gap-2">
                            <button className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white"
                                onClick={() => doResume(resume.row.activityId, false)}>
                                Skip missed dates
                            </button>
                            <button className={box} onClick={() => doResume(resume.row.activityId, true)}>
                                Create missed tasks
                            </button>
                            <button className="px-3 text-sm text-slate-500" onClick={() => setResume(null)}>
                                Cancel
                            </button>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
};

export default ActivityCalendar;