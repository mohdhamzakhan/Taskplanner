import React, { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { api } from "../../services/api";
import { useAuth } from "../../../hooks/useauth";
import AssigneePicker from "../../Common/Assigneepicker";

interface Milestone {
    milestoneId: string;
    title: string;
    targetDate: string;
    deadline: string | null;
    status: string;
    assigneeLdapUid: string | null;
    assigneeName: string | null;
    linkedTaskId: string | null;
}

interface Props { taskId: string; deadline: string; isOwner: boolean; isAssignee: boolean; }

const day = (v: string) => v.slice(0, 10);
const box = "rounded-xl border border-slate-300 px-3 py-2 text-sm";
const blank = { title: "", targetDate: "", deadline: "", assigneeLdapUid: "", assigneeName: "" };

const Milestones: React.FC<Props> = ({ taskId, deadline, isOwner, isAssignee }) => {
    const { user } = useAuth();
    const navigate = useNavigate();
    const [items, setItems] = useState<Milestone[]>([]);
    const [draft, setDraft] = useState(blank);
    const [assigning, setAssigning] = useState("");
    const [error, setError] = useState("");
    const url = `/api/tasks/${taskId}/milestones`;
    const manages = isOwner || isAssignee;
    const today = new Date().toLocaleDateString("en-CA");

    const load = useCallback(async () => {
        setItems((await api.get<Milestone[]>(url)).data);
    }, [url]);

    useEffect(() => { load().catch(() => setError("Could not load milestones")); }, [load]);

    const run = async (action: () => Promise<unknown>) => {
        setError("");
        try { await action(); await load(); }
        catch (e: any) { setError(e?.response?.data?.message || "Could not save the milestone"); }
    };

    return (
        <section className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
            <div className="mb-4 flex items-center justify-between">
                <h3 className="text-xl font-bold text-slate-900">Milestones</h3>
                {items.length > 0 && (
                    <span className="text-sm text-slate-500">
                        {items.filter(m => m.status === "Completed").length} of {items.length} done
                    </span>
                )}
            </div>

            {items.map(m => {
                const due = day(m.deadline ?? m.targetDate);
                const open = m.status !== "Completed" && m.status !== "Cancelled";
                const late = open && due < today;
                const mine = m.assigneeLdapUid === user?.uid;
                return (
                    <div key={m.milestoneId} className={`mb-3 rounded-2xl p-4 ${late ? "bg-red-50" : "bg-slate-50"}`}>
                        <p className="font-semibold text-slate-800">{m.title}</p>
                        <p className="text-xs text-slate-500">
                            Target {day(m.targetDate)}, deadline {due}. {late ? "Overdue" : m.status}
                            {m.assigneeName && `, assigned to ${m.assigneeName}`}
                        </p>

                        {m.linkedTaskId ? (
                            <button type="button" className="mt-2 text-sm font-medium text-blue-600 hover:underline"
                                onClick={() => navigate(`/tasks/${m.linkedTaskId}`)}>
                                Open task
                            </button>
                        ) : (manages || mine) && (
                            <div className="mt-2 flex flex-wrap gap-2">
                                {["Pending", "InProgress", "Completed", "Cancelled"]
                                    .filter(s => s !== m.status)
                                    .map(s => (
                                        <button key={s} type="button" className={`${box} bg-white`}
                                            onClick={() => run(() => api.put(`${url}/${m.milestoneId}`, { status: s }))}>
                                            {s}
                                        </button>
                                    ))}
                                {manages && (
                                    <button type="button" className="rounded-xl bg-blue-600 px-3 py-2 text-sm text-white"
                                        onClick={() => setAssigning(m.milestoneId)}>
                                        Assign as a task
                                    </button>
                                )}
                            </div>
                        )}

                        {assigning === m.milestoneId && (
                            <div className="mt-2">
                                <AssigneePicker onChange={d => {
                                    if (!d.uid) return;
                                    setAssigning("");
                                    run(() => api.put(`${url}/${m.milestoneId}`,
                                        { assigneeLdapUid: d.uid, assigneeName: d.name }));
                                }} />
                            </div>
                        )}
                    </div>
                );
            })}

            {manages && (
                <div className="space-y-3">
                    <div className="flex flex-wrap items-end gap-3">
                        <input className={`${box} flex-1`} placeholder="New milestone" value={draft.title}
                            onChange={e => setDraft({ ...draft, title: e.target.value })} />
                        {(["targetDate", "deadline"] as const).map(k => (
                            <label key={k} className="flex flex-col text-xs text-slate-500">
                                {k === "deadline" ? "Deadline" : "Target date"}
                                <input type="date" className={box} max={day(deadline)} value={draft[k]}
                                    onChange={e => setDraft({ ...draft, [k]: e.target.value })} />
                            </label>
                        ))}
                    </div>
                    <div>
                        <p className="text-xs text-slate-500">Assign to (optional). The milestone becomes a task for that person.</p>
                        <AssigneePicker selectedUid={draft.assigneeLdapUid} selectedName={draft.assigneeName}
                            onChange={d => !d.isOther && setDraft(p => ({
                                ...p, assigneeLdapUid: d.uid || "", assigneeName: d.name || "",
                            }))} />
                    </div>
                    <button type="button" className="rounded-xl bg-blue-600 px-4 py-2 text-sm text-white disabled:opacity-50"
                        disabled={!draft.title.trim() || !draft.targetDate || !draft.deadline}
                        onClick={() => run(async () => {
                            await api.post(url, {
                                title: draft.title, targetDate: draft.targetDate, deadline: draft.deadline,
                                assigneeLdapUid: draft.assigneeLdapUid || undefined,
                                assigneeName: draft.assigneeName || undefined,
                            });
                            setDraft(blank);
                        })}>
                        Add milestone
                    </button>
                </div>
            )}
            {error && <p className="mt-2 text-sm text-red-600">{error}</p>}
        </section>
    );
};

export default Milestones;