import React, { useCallback, useEffect, useState } from "react";
import { format } from "date-fns";
import { api } from "../../services/api";

interface Milestone {
    milestoneId: string;
    title: string;
    targetDate: string;
    completedAt: string | null;
}

interface Props {
    taskId: string;
    deadline: string;
    isOwner: boolean;
    isAssignee: boolean;
}

const day = (value: string) => value.slice(0, 10);

const Milestones: React.FC<Props> = ({ taskId, deadline, isOwner, isAssignee }) => {
    const [items, setItems] = useState<Milestone[]>([]);
    const [title, setTitle] = useState("");
    const [date, setDate] = useState("");
    const [error, setError] = useState("");
    const [busy, setBusy] = useState(false);

    const canEdit = isOwner || isAssignee;
    const url = `/api/tasks/${taskId}/milestones`;
    const today = format(new Date(), "yyyy-MM-dd");
    const done = items.filter(m => m.completedAt).length;

    const load = useCallback(async () => {
        const { data } = await api.get<Milestone[]>(url);
        setItems(data);
    }, [url]);

    useEffect(() => {
        load().catch(() => setError("Could not load milestones"));
    }, [load]);

    // Runs a change, reloads the list and shows the server's message on failure
    const run = async (action: () => Promise<unknown>) => {
        setBusy(true);
        setError("");
        try {
            await action();
            await load();
        } catch (e: any) {
            setError(e?.response?.data?.message || "Could not save the milestone");
        } finally {
            setBusy(false);
        }
    };

    const add = () =>
        run(async () => {
            await api.post(url, { title, targetDate: date, done: false });
            setTitle("");
            setDate("");
        });

    const save = (m: Milestone, targetDate: string, isDone: boolean) =>
        run(() => api.put(`${url}/${m.milestoneId}`, { title: m.title, targetDate, done: isDone }));

    return (
        <section className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
            <div className="mb-4 flex items-center justify-between">
                <h3 className="text-xl font-bold text-slate-900">Milestones</h3>
                {items.length > 0 && (
                    <span className="text-sm text-slate-500">{done} of {items.length} done</span>
                )}
            </div>

            {items.length === 0 && (
                <p className="text-sm text-slate-400">No milestones yet.</p>
            )}

            <ul className="space-y-2">
                {items.map(m => {
                    const late = !m.completedAt && day(m.targetDate) < today;
                    return (
                        <li
                            key={m.milestoneId}
                            className={`flex flex-wrap items-center gap-3 rounded-2xl px-4 py-3 ${late ? "bg-red-50" : "bg-slate-50"}`}
                        >
                            <input
                                type="checkbox"
                                aria-label={`Mark ${m.title} done`}
                                checked={!!m.completedAt}
                                disabled={!canEdit || busy}
                                onChange={e => save(m, day(m.targetDate), e.target.checked)}
                                className="h-5 w-5 accent-blue-600"
                            />
                            <span className={`flex-1 text-sm font-medium ${m.completedAt ? "text-slate-400 line-through" : "text-slate-800"}`}>
                                {m.title}
                            </span>
                            {late && <span className="text-xs font-semibold text-red-600">Overdue</span>}
                            <input
                                type="date"
                                aria-label={`Target date for ${m.title}`}
                                value={day(m.targetDate)}
                                max={day(deadline)}
                                disabled={!canEdit || busy}
                                onChange={e => e.target.value && save(m, e.target.value, !!m.completedAt)}
                                className="rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-sm"
                            />
                            {isOwner && (
                                <button
                                    type="button"
                                    disabled={busy}
                                    onClick={() => run(() => api.delete(`${url}/${m.milestoneId}`))}
                                    className="text-sm text-red-600 hover:underline"
                                >
                                    Delete
                                </button>
                            )}
                        </li>
                    );
                })}
            </ul>

            {canEdit && (
                <div className="mt-4 flex flex-col gap-3 md:flex-row">
                    <input
                        value={title}
                        maxLength={300}
                        onChange={e => setTitle(e.target.value)}
                        placeholder="Milestone title"
                        className="flex-1 rounded-2xl border border-slate-300 px-4 py-3 text-sm outline-none focus:border-blue-500"
                    />
                    <input
                        type="date"
                        aria-label="Target date"
                        value={date}
                        max={day(deadline)}
                        onChange={e => setDate(e.target.value)}
                        className="rounded-2xl border border-slate-300 px-4 py-3 text-sm"
                    />
                    <button
                        type="button"
                        onClick={add}
                        disabled={busy || !title.trim() || !date}
                        className="rounded-2xl bg-blue-600 px-5 py-3 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50"
                    >
                        Add milestone
                    </button>
                </div>
            )}

            {error && <p className="mt-3 text-sm text-red-600">{error}</p>}
        </section>
    );
};

export default Milestones;