import React, { useEffect, useState } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { format } from "date-fns";
import Milestones from "./Milestones";

import type {
    Task,
    TaskStatus,
    AddCommentPayload,
    DelegateTaskPayload,
    UpdateTaskPayload,
} from "../../types";

import {
    getTask,
    updateTask,
    deleteTask,
    addComment,
    delegateTask,
} from "../../services/api";

import { useAuth } from "../../../hooks/useauth";
import DelegationChainModal from "../Delegationchainmodal";
import AssigneePicker from "../../Common/Assigneepicker";

const STATUSES: TaskStatus[] = [
    "Pending",
    "InProgress",
    "Delegated",
    "Completed",
    "Overdue",
    "Cancelled",
];

const PRIORITIES = ["Low", "Medium", "High", "Critical"] as const;
const DEPARTMENTS = ["HR", "IT", "Sales", "Management", "Other"];

// Helper: convert UTC ISO string → local datetime-local input value
const toLocalInput = (iso?: string): string => {
    if (!iso) return "";
    const d = new Date(iso);
    const offset = d.getTimezoneOffset() * 60000;
    return new Date(d.getTime() - offset).toISOString().slice(0, 16);
};

const TaskDetail: React.FC = () => {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();
    const { user } = useAuth();

    const [task, setTask] = useState<Task | null>(null);
    const [loading, setLoading] = useState(true);

    const [showChain, setShowChain] = useState(false);
    const [showDelegate, setShowDelegate] = useState(false);
    const [showEdit, setShowEdit] = useState(false);

    const [commentText, setCommentText] = useState("");
    const [commentStatus, setCommentStatus] = useState("");

    const [commenting, setCommenting] = useState(false);
    const [updating, setUpdating] = useState(false);
    const [delegating, setDelegating] = useState(false);
    const [saving, setSaving] = useState(false);
    const [editError, setEditError] = useState("");

    const [delError, setDelError] = useState("");

    const [delForm, setDelForm] = useState({
        uid: "",
        name: "",
        isOther: false,
        otherName: "",
        notes: "",
    });

    // Edit form state — initialised when edit panel opens
    const [editForm, setEditForm] = useState({
        title: "",
        description: "",
        startDate: "",
        followUpDate: "",
        deadline: "",
        priority: "",
        department: "",
        category: "",
    });

    useEffect(() => {
        if (!id) return;
        setLoading(true);
        getTask(id)
            .then(setTask)
            .catch(() => navigate("/tasks"))
            .finally(() => setLoading(false));

    }, [id, navigate]);

    if (loading) {
        return (
            <div className="flex h-72 items-center justify-center">
                <div className="h-12 w-12 animate-spin rounded-full border-4 border-slate-200 border-t-blue-600" />
            </div>
        );
    }

    if (!task) return null;

    const isCreator = user?.uid === task.createdByLdapUid;



    const lastDelegate =
        task.delegationChain[task.delegationChain.length - 1];

    const effectiveAssignee = task.displayAssigneeName;
    const isCurrentAssignee = !!user && user.uid === task.assigneeLdapUid;
    const canDelegate =
        (isCreator || isCurrentAssignee) &&
        !["Completed", "Cancelled"].includes(task.status);
    const canEdit = isCreator || isCurrentAssignee;

    console.log({
        userUid: user?.uid,
        taskAssigneeLdapUid: task.assigneeLdapUid,
        userDisplayName: user?.displayName,
        effectiveAssignee,
        isCurrentAssignee,
        canDelegate,
    });
    
    const daysLeft = Math.ceil(
        (new Date(task.deadline).getTime() - Date.now()) / 86400000
    );

    // ── Open edit panel ─────────────────────────────────────────
    const openEdit = () => {
        setEditForm({
            title: task.title,
            description: task.description ?? "",
            startDate: toLocalInput(task.startDate),
            followUpDate: toLocalInput(task.followUpDate),
            deadline: toLocalInput(task.deadline),
            priority: task.priority,
            department: task.department ?? "",
            category: task.category ?? "",
        });
        setEditError("");
        setShowEdit(true);
    };

    // ── Save edit ───────────────────────────────────────────────
    const handleSaveEdit = async () => {
        if (!id) return;
        if (!editForm.title.trim()) { setEditError("Title is required"); return; }
        if (!editForm.deadline) { setEditError("Deadline is required"); return; }

        setSaving(true);
        setEditError("");
        try {
            const payload: UpdateTaskPayload = {
                title: editForm.title || undefined,
                description: editForm.description || undefined,
                startDate: editForm.startDate ? new Date(editForm.startDate).toISOString() : undefined,
                followUpDate: editForm.followUpDate ? new Date(editForm.followUpDate).toISOString() : undefined,
                deadline: editForm.deadline ? new Date(editForm.deadline).toISOString() : undefined,
                priority: editForm.priority as any || undefined,
                department: editForm.department || undefined,
                category: editForm.category || undefined,
            };
            const updated = await updateTask(id, payload);
            setTask(updated);
            setShowEdit(false);
        } catch (e: any) {
            setEditError(e?.response?.data?.message || "Failed to save changes");
        } finally {
            setSaving(false);
        }
    };

    const handleStatusChange = async (status: string) => {
        if (!id) return;
        setUpdating(true);
        try {
            const updated = await updateTask(id, { status: status as TaskStatus });
            setTask(updated);
        } finally {
            setUpdating(false);
        }
    };

    const handleDelete = async () => {
        if (!id) return;
        if (!window.confirm("Delete this task?")) return;
        await deleteTask(id);
        navigate("/tasks");
    };

    const handleComment = async () => {
        if (!id || !commentText.trim()) return;
        setCommenting(true);
        try {
            const payload: AddCommentPayload = {
                content: commentText,
                newStatus: commentStatus || undefined,
            };
            await addComment(id, payload);
            const refreshed = await getTask(id);
            setTask(refreshed);
            setCommentText("");
            setCommentStatus("");
        } finally {
            setCommenting(false);
        }
    };

    const handleDelegate = async () => {
        if (!id) return;
        if (delForm.isOther && !delForm.otherName.trim()) { setDelError("Enter assignee name"); return; }
        if (!delForm.isOther && !delForm.uid) { setDelError("Select assignee"); return; }
        setDelegating(true);
        setDelError("");
        try {
            const payload: DelegateTaskPayload = {
                toLdapUid: delForm.isOther ? undefined : delForm.uid,
                toName: delForm.isOther ? undefined : delForm.name,
                isOtherAssignee: delForm.isOther,
                toOtherName: delForm.isOther ? delForm.otherName : undefined,
                notes: delForm.notes || undefined,
            };
            const updated = await delegateTask(id, payload);
            setTask(updated);
            setShowDelegate(false);
        } catch (e: any) {
            setDelError(e?.response?.data?.message || "Delegation failed");
        } finally {
            setDelegating(false);
        }
    };

    return (
        <div className="mx-auto max-w-7xl space-y-6">
            {/* Back */}
            <button
                onClick={() => navigate("/tasks")}
                className="inline-flex items-center gap-2 rounded-2xl bg-white px-4 py-2 text-sm font-medium text-slate-600 shadow-sm hover:bg-slate-50"
            >
                ← Back to Tasks
            </button>

            <div className="grid gap-6 xl:grid-cols-3">
                {/* LEFT */}
                <div className="space-y-6 xl:col-span-2">
                    {/* Hero */}
                    <section className="rounded-3xl border border-blue-100 bg-gradient-to-br from-blue-50 via-white to-white p-6 shadow-sm">
                        <div className="flex flex-col gap-4 lg:flex-row lg:justify-between">
                            <div className="space-y-4">
                                <div className="flex flex-wrap gap-2">
                                    <StatusBadge status={task.statusLabel} />
                                    <PriorityBadge value={task.priorityLabel} />
                                    {task.department && <Chip>{task.department}</Chip>}
                                    {task.category && <Chip color="blue">{task.category}</Chip>}
                                    {task.isAiGenerated && <Chip color="purple">AI Generated</Chip>}
                                    {task.isOverdue && <Chip color="red">Overdue</Chip>}
                                </div>
                                {task.parentTaskId && (
                                    <button onClick={() => navigate(`/tasks/${task.parentTaskId}`)}
                                        className="text-sm font-medium text-blue-600 hover:underline">
                                        ← This task is a milestone of a larger task
                                    </button>
                                )}
                                <h1 className="text-3xl font-bold leading-tight text-slate-900">
                                    {task.title}
                                </h1>
                                {task.description && (
                                    <p className="rounded-2xl bg-white/80 p-4 text-sm leading-7 text-slate-600">
                                        {task.description}
                                    </p>
                                )}
                            </div>

                            <div className="flex h-fit gap-2">
                                {canEdit && (
                                    <button
                                        onClick={openEdit}
                                        className="rounded-2xl bg-blue-50 px-4 py-2 text-sm font-semibold text-blue-700 hover:bg-blue-100"
                                    >
                                        ✏ Edit
                                    </button>
                                )}
                                {isCreator && (
                                    <button
                                        onClick={handleDelete}
                                        className="rounded-2xl bg-red-50 px-4 py-2 text-sm font-semibold text-red-600 hover:bg-red-100"
                                    >
                                        Delete
                                    </button>
                                )}
                            </div>
                        </div>
                    </section>

                    {/* ── EDIT PANEL ─────────────────────────────────────── */}
                    {showEdit && (
                        <section className="rounded-3xl border border-blue-200 bg-gradient-to-br from-blue-50 via-white to-white p-6 shadow-sm">
                            <div className="mb-5 flex items-center justify-between">
                                <h3 className="text-xl font-bold text-slate-900">Edit Task</h3>
                                <button
                                    onClick={() => setShowEdit(false)}
                                    className="rounded-2xl bg-white px-3 py-1.5 text-sm font-medium text-slate-500 shadow-sm hover:bg-slate-50"
                                >
                                    ✕ Close
                                </button>
                            </div>

                            <div className="space-y-5">
                                {/* Title */}
                                <div>
                                    <label className="mb-1.5 block text-xs font-semibold uppercase tracking-wide text-slate-500">
                                        Title <span className="text-red-500">*</span>
                                    </label>
                                    <input
                                        type="text"
                                        value={editForm.title}
                                        onChange={e => setEditForm(f => ({ ...f, title: e.target.value }))}
                                        placeholder="Task title..."
                                        className="w-full rounded-2xl border border-slate-300 px-4 py-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                                    />
                                </div>

                                {/* Description */}
                                <div>
                                    <label className="mb-1.5 block text-xs font-semibold uppercase tracking-wide text-slate-500">
                                        Description
                                    </label>
                                    <textarea
                                        rows={3}
                                        value={editForm.description}
                                        onChange={e => setEditForm(f => ({ ...f, description: e.target.value }))}
                                        placeholder="Add context or instructions..."
                                        className="w-full rounded-2xl border border-slate-300 px-4 py-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                                    />
                                </div>

                                {/* Dates — 3 columns */}
                                <div className="grid gap-4 md:grid-cols-3">
                                    <div>
                                        <label className="mb-1.5 block text-xs font-semibold uppercase tracking-wide text-slate-500">
                                            Start Date
                                        </label>
                                        <input
                                            type="datetime-local"
                                            value={editForm.startDate}
                                            onChange={e => setEditForm(f => ({ ...f, startDate: e.target.value }))}
                                            className="w-full rounded-2xl border border-slate-300 px-4 py-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                                        />
                                    </div>
                                    <div>
                                        <label className="mb-1.5 block text-xs font-semibold uppercase tracking-wide text-slate-500">
                                            Follow-up Date
                                        </label>
                                        <input
                                            type="datetime-local"
                                            value={editForm.followUpDate}
                                            onChange={e => setEditForm(f => ({ ...f, followUpDate: e.target.value }))}
                                            className="w-full rounded-2xl border border-slate-300 px-4 py-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                                        />
                                    </div>
                                    <div>
                                        <label className="mb-1.5 block text-xs font-semibold uppercase tracking-wide text-slate-500">
                                            Deadline <span className="text-red-500">*</span>
                                        </label>
                                        <input
                                            type="datetime-local"
                                            value={editForm.deadline}
                                            onChange={e => setEditForm(f => ({ ...f, deadline: e.target.value }))}
                                            className="w-full rounded-2xl border border-slate-300 px-4 py-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                                        />
                                    </div>
                                </div>

                                {/* Priority pills */}
                                <div>
                                    <label className="mb-2 block text-xs font-semibold uppercase tracking-wide text-slate-500">
                                        Priority
                                    </label>
                                    <div className="flex flex-wrap gap-2">
                                        {PRIORITIES.map(p => {
                                            const active = editForm.priority === p;
                                            const map: Record<string, string> = {
                                                Low: active ? "bg-slate-700 text-white" : "bg-slate-100 text-slate-600 hover:bg-slate-200",
                                                Medium: active ? "bg-amber-500 text-white" : "bg-amber-50 text-amber-700 hover:bg-amber-100",
                                                High: active ? "bg-red-600 text-white" : "bg-red-50 text-red-700 hover:bg-red-100",
                                                Critical: active ? "bg-purple-700 text-white" : "bg-purple-50 text-purple-700 hover:bg-purple-100",
                                            };
                                            return (
                                                <button
                                                    key={p}
                                                    type="button"
                                                    onClick={() => setEditForm(f => ({ ...f, priority: p }))}
                                                    className={`rounded-2xl px-4 py-2 text-sm font-semibold transition-all ${map[p]}`}
                                                >
                                                    {p}
                                                </button>
                                            );
                                        })}
                                    </div>
                                </div>

                                {/* Department + Category */}
                                <div className="grid gap-4 md:grid-cols-2">
                                    <div>
                                        <label className="mb-1.5 block text-xs font-semibold uppercase tracking-wide text-slate-500">
                                            Department
                                        </label>
                                        <select
                                            value={editForm.department}
                                            onChange={e => setEditForm(f => ({ ...f, department: e.target.value }))}
                                            className="w-full rounded-2xl border border-slate-300 px-4 py-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                                        >
                                            <option value="">Select department</option>
                                            {DEPARTMENTS.map(d => (
                                                <option key={d} value={d}>{d}</option>
                                            ))}
                                        </select>
                                    </div>
                                    <div>
                                        <label className="mb-1.5 block text-xs font-semibold uppercase tracking-wide text-slate-500">
                                            Category / Tag
                                        </label>
                                        <input
                                            type="text"
                                            value={editForm.category}
                                            onChange={e => setEditForm(f => ({ ...f, category: e.target.value }))}
                                            placeholder="e.g. Q2-Review, Onboarding..."
                                            className="w-full rounded-2xl border border-slate-300 px-4 py-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                                        />
                                    </div>
                                </div>

                                {/* Error */}
                                {editError && (
                                    <div className="rounded-2xl bg-red-50 px-4 py-3 text-sm font-medium text-red-700">
                                        {editError}
                                    </div>
                                )}

                                {/* Actions */}
                                <div className="flex gap-3 border-t border-blue-100 pt-4">
                                    <button
                                        onClick={handleSaveEdit}
                                        disabled={saving}
                                        className="rounded-2xl bg-blue-600 px-6 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50"
                                    >
                                        {saving ? "Saving..." : "Save Changes"}
                                    </button>
                                    <button
                                        onClick={() => setShowEdit(false)}
                                        className="rounded-2xl border border-slate-300 bg-white px-6 py-2.5 text-sm font-semibold text-slate-700 hover:bg-slate-50"
                                    >
                                        Cancel
                                    </button>
                                </div>
                            </div>
                        </section>
                    )}

                    {/* Dates */}
                    <section className="grid gap-4 md:grid-cols-3">
                        <DateCard label="Start Date" date={task.startDate} color="green" />
                        <DateCard label="Follow-up" date={task.followUpDate} color="blue" />
                        <DateCard
                            label="Deadline"
                            date={task.deadline}
                            color={task.isOverdue ? "red" : "amber"}
                            sub={
                                task.isOverdue
                                    ? `${Math.abs(daysLeft)} days overdue`
                                    : daysLeft === 0
                                        ? "Due today"
                                        : `${daysLeft} days left`
                            }
                        />
                    </section>

                    <Milestones
                        taskId={task.taskId}
                        deadline={task.deadline}
                        isOwner={isCreator}
                        isAssignee={isCurrentAssignee}
                    />

                    {/* Actions */}
                    <section className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                        <h3 className="mb-4 text-sm font-semibold uppercase tracking-wide text-slate-500">
                            Quick Actions
                        </h3>
                        <div className="flex flex-wrap gap-2">
                            {canEdit && STATUSES.filter(x => x !== task.status).map(status => (
                                <button
                                    key={status}
                                    disabled={updating}
                                    onClick={() => handleStatusChange(status)}
                                    className="rounded-2xl bg-slate-100 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-200 disabled:opacity-50"
                                >
                                    {status}
                                </button>
                            ))}
                            {canDelegate && (
                                <button
                                    onClick={() => setShowDelegate(true)}
                                    className="rounded-2xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700"
                                >
                                    Delegate
                                </button>
                            )}
                            {task.delegationChain.length > 0 && (
                                <button
                                    onClick={() => setShowChain(true)}
                                    className="rounded-2xl bg-violet-50 px-4 py-2 text-sm font-semibold text-violet-700 hover:bg-violet-100"
                                >
                                    View Chain
                                </button>

                            )}
                        </div>
                    </section>

                    {/* Delegate */}
                    {showDelegate && (
                        <section className="rounded-3xl border border-blue-200 bg-blue-50 p-6 shadow-sm relative z-10">
                            <h3 className="mb-4 text-lg font-bold text-slate-900">Delegate Task</h3>
                            <div className="space-y-4">
                                <AssigneePicker
                                    selectedUid={delForm.uid}
                                    selectedName={delForm.name}
                                    isOther={delForm.isOther}
                                    otherName={delForm.otherName}
                                    onChange={(d: any) =>
                                        setDelForm(p => ({
                                            ...p,
                                            uid: d.uid || "",
                                            name: d.name || "",
                                            isOther: d.isOther,
                                            otherName: d.otherName || "",
                                        }))
                                    }
                                />
                                <textarea
                                    rows={3}
                                    value={delForm.notes}
                                    onChange={e => setDelForm(p => ({ ...p, notes: e.target.value }))}
                                    placeholder="Notes..."
                                    className="w-full rounded-2xl border border-slate-300 px-4 py-3 outline-none focus:border-blue-500"
                                />
                                {delError && <p className="text-sm text-red-600">{delError}</p>}
                                <div className="flex gap-3">
                                    <button
                                        onClick={handleDelegate}
                                        disabled={delegating}
                                        className="rounded-2xl bg-blue-600 px-5 py-2 text-sm font-semibold text-white hover:bg-blue-700"
                                    >
                                        {delegating ? "Delegating..." : "Confirm"}
                                    </button>
                                    <button
                                        onClick={() => setShowDelegate(false)}
                                        className="rounded-2xl border bg-white px-5 py-2 text-sm font-semibold text-slate-700"
                                    >
                                        Cancel
                                    </button>
                                </div>
                            </div>
                        </section>
                    )}

                    {/* Comments */}
                    <section className="rounded-3xl border border-blue-100 bg-white shadow-sm">
                        <div className="rounded-t-3xl bg-blue-50 px-6 py-4">
                            <h3 className="text-xl font-bold text-slate-900">Activity & Updates</h3>
                        </div>
                        <div className="space-y-4 p-6">
                            {task.comments.length === 0 ? (
                                <p className="text-sm text-slate-400">No activity yet.</p>
                            ) : (
                                task.comments.map(c => (
                                    <div key={c.commentId} className="rounded-2xl bg-slate-50 p-4">
                                        <div className="mb-2 flex items-center justify-between gap-3">
                                            <span className="font-semibold text-slate-800">{c.authorName}</span>
                                            <span className="text-xs text-slate-400">
                                                {format(new Date(c.createdAt), "dd MMM yyyy HH:mm")}
                                            </span>
                                        </div>
                                        {c.isStatusUpdate && c.previousStatus && c.newStatus && (
                                            <p className="mb-1 text-xs text-slate-400">
                                                Status: <span className="font-semibold">{c.previousStatus}</span>
                                                {" → "}
                                                <span className="font-semibold text-blue-600">{c.newStatus}</span>
                                            </p>
                                        )}
                                        <p className="text-sm text-slate-600">{c.content}</p>
                                    </div>
                                ))
                            )}
                            <div className="border-t pt-5">
                                <textarea
                                    rows={3}
                                    value={commentText}
                                    onChange={e => setCommentText(e.target.value)}
                                    placeholder="Write update..."
                                    className="w-full rounded-2xl border border-slate-300 px-4 py-3 outline-none focus:border-blue-500"
                                />
                                <div className="mt-4 flex flex-col gap-3 md:flex-row">
                                    <select
                                        value={commentStatus}
                                        onChange={e => setCommentStatus(e.target.value)}
                                        className="rounded-2xl border border-slate-300 px-4 py-3 text-sm"
                                    >
                                        <option value="">Comment only</option>
                                        {canEdit && STATUSES.filter(x => x !== task.status).map(s => (
                                            <option key={s} value={s}>Change to {s}</option>
                                        ))}
                                    </select>
                                    <button
                                        onClick={handleComment}
                                        disabled={commenting || !commentText.trim()}
                                        className="rounded-2xl bg-blue-600 px-5 py-3 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50"
                                    >
                                        {commenting ? "Posting..." : "Post Update"}
                                    </button>
                                </div>
                            </div>
                        </div>
                    </section>
                </div>

                {/* RIGHT — unchanged */}
                <div className="space-y-6">
                    <InfoCard title="Created By" value={task.createdByName} color="blue" />
                    <InfoCard title="Assignee" value={effectiveAssignee} color="violet" />
                    <InfoCard
                        title="Created On"
                        value={format(new Date(task.createdAt), "dd MMM yyyy")}
                        color="green"
                    />
                    {task.watchers.length > 0 && (
                        <section className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                            <h3 className="mb-4 text-lg font-bold text-slate-900">Watchers</h3>
                            <div className="space-y-2">
                                {task.watchers.map(w => (
                                    <div
                                        key={w.ldapUid}
                                        className="rounded-2xl bg-slate-50 px-3 py-2 text-sm font-medium text-slate-700"
                                    >
                                        {w.displayName}
                                    </div>
                                ))}
                            </div>
                        </section>
                    )}
                </div>
            </div>

            {showChain && (
                <DelegationChainModal
                    chain={task.delegationChain}
                    originalAssigneeName={task.createdByName}
                    onClose={() => setShowChain(false)}
                />
            )}
        </div>
    );
};

/* ── Helpers — unchanged from your version ───────────────── */

const Chip = ({ children, color = "slate" }: any) => {
    const map: any = {
        slate: "bg-slate-100 text-slate-700",
        blue: "bg-blue-100 text-blue-700",
        purple: "bg-violet-100 text-violet-700",
        red: "bg-red-100 text-red-700",
    };
    return (
        <span className={`rounded-full px-3 py-1 text-xs font-semibold ${map[color]}`}>
            {children}
        </span>
    );
};

const StatusBadge = ({ status }: any) => {
    const map: any = {
        Pending: "bg-slate-100 text-slate-700",
        InProgress: "bg-blue-100 text-blue-700",
        Delegated: "bg-orange-100 text-orange-700",
        Completed: "bg-green-100 text-green-700",
        Overdue: "bg-red-100 text-red-700",
        Cancelled: "bg-slate-200 text-slate-700",
    };
    return (
        <span className={`rounded-full px-3 py-1 text-xs font-semibold ${map[status]}`}>
            {status}
        </span>
    );
};

const PriorityBadge = ({ value }: any) => {
    const map: any = {
        Low: "bg-slate-100 text-slate-700",
        Medium: "bg-amber-100 text-amber-700",
        High: "bg-red-100 text-red-700",
        Critical: "bg-purple-100 text-purple-700",
    };
    return (
        <span className={`rounded-full px-3 py-1 text-xs font-semibold ${map[value]}`}>
            {value}
        </span>
    );
};

const DateCard = ({ label, date, color, sub }: any) => {
    const map: any = {
        green: "from-emerald-50 to-white border-emerald-100",
        blue: "from-blue-50 to-white border-blue-100",
        amber: "from-amber-50 to-white border-amber-100",
        red: "from-red-50 to-white border-red-100",
    };
    return (
        <div className={`rounded-3xl border bg-gradient-to-br ${map[color]} p-5 shadow-sm`}>
            <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">{label}</p>
            {date ? (
                <>
                    <p className="mt-2 text-lg font-bold text-slate-900">
                        {format(new Date(date), "dd MMM yyyy")}
                    </p>
                    {sub && <p className="mt-1 text-xs text-slate-500">{sub}</p>}
                </>
            ) : (
                <p className="mt-2 text-sm text-slate-400">Not set</p>
            )}
        </div>
    );
};

const InfoCard = ({ title, value, color }: any) => {
    const map: any = {
        blue: "from-blue-50 to-white border-blue-100",
        violet: "from-violet-50 to-white border-violet-100",
        green: "from-emerald-50 to-white border-emerald-100",
    };
    return (
        <section className={`rounded-3xl border bg-gradient-to-br ${map[color]} p-6 shadow-sm`}>
            <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">{title}</p>
            <h3 className="mt-3 text-lg font-bold text-slate-900">{value}</h3>
        </section>
    );
};

export default TaskDetail;