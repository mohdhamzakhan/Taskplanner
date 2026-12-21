import React, { useState, useEffect } from "react";
import { useNavigate } from "react-router-dom";
import type { CreateTaskPayload, TaskPriority } from "../../types";
import { DEPARTMENTS } from "../../types";
import { createTask, getUsers } from "../../services/api";
import AssigneePicker from "../../Common/Assigneepicker";
import MilestoneFields, { checkMilestones, type MilestoneDraft } from "./MilestoneFields";
import { api } from "../../services/api";

const priorities: {
    value: TaskPriority;
    label: string;
    color: string;
}[] = [
        { value: "Low", label: "Low", color: "bg-slate-100 text-slate-700" },
        { value: "Medium", label: "Medium", color: "bg-yellow-100 text-yellow-700" },
        { value: "High", label: "High", color: "bg-orange-100 text-orange-700" },
        { value: "Critical", label: "Critical", color: "bg-red-100 text-red-700" },
    ];


const TaskForm: React.FC = () => {
    const navigate = useNavigate();

    const [loading, setLoading] = useState(false);
    const [error, setError] = useState("");

    const [users, setUsers] = useState<{ uid: string; displayName: string }[]>(
        []
    );

    const [watcherSearch, setWatcherSearch] = useState("");
    const [watcherResults, setWatcherResults] = useState<any[]>([]);
    const [watcherLoading, setWatcherLoading] = useState(false);
    const [milestones, setMilestones] = useState<MilestoneDraft[]>([]);

    const [form, setForm] = useState({
        title: "",
        description: "",
        startDate: "",
        followUpDate: "",
        deadline: "",
        priority: "Medium" as TaskPriority,
        department: "",
        category: "",
        assigneeLdapUid: "",
        assigneeName: "",
        isOtherAssignee: false,
        assigneeOtherName: "",
        watcherUids: [] as string[],
    });

    useEffect(() => {
        getUsers().then(setUsers).catch(() => { });
        setForm((p) => ({
            ...p,
            startDate: toLocalDate(new Date()),
        }));
    }, []);

    useEffect(() => {
        const timer = setTimeout(async () => {
            if (!watcherSearch.trim()) {
                setWatcherResults([]);
                return;
            }

            setWatcherLoading(true);

            try {
                const res = await getUsers(watcherSearch);
                setWatcherResults(res || []);
            } finally {
                setWatcherLoading(false);
            }
        }, 300);

        return () => clearTimeout(timer);
    }, [watcherSearch]);

    const toLocalDate = (date: Date) => {
        const off = date.getTimezoneOffset() * 60000;
        return new Date(date.getTime() - off).toISOString().slice(0, 16);
    };

    const setF = (patch: Partial<typeof form>) =>
        setForm((prev) => ({ ...prev, ...patch }));

    const filteredUsers = users.filter(
        (u) =>
            u.displayName.toLowerCase().includes(watcherSearch.toLowerCase()) &&
            !form.watcherUids.includes(u.uid)
    );

    const submit = async (e: React.FormEvent) => {
        e.preventDefault();

        if (!form.title.trim()) return setError("Task title is required");
        if (!form.deadline) return setError("Deadline is required");
        const milestoneError = checkMilestones(milestones, form.deadline);
        if (milestoneError) return setError(milestoneError);
        setError("");
        setLoading(true);

        try {
            const payload: CreateTaskPayload = {
                title: form.title,
                description: form.description || undefined,
                startDate: new Date(form.startDate).toISOString(),
                followUpDate: form.followUpDate
                    ? new Date(form.followUpDate).toISOString()
                    : undefined,
                deadline: new Date(form.deadline).toISOString(),
                priority: form.priority,
                department: form.department || undefined,
                category: form.category || undefined,
                assigneeLdapUid: form.isOtherAssignee
                    ? undefined
                    : form.assigneeLdapUid || undefined,
                assigneeName: form.isOtherAssignee
                    ? undefined
                    : form.assigneeName || undefined,
                isOtherAssignee: form.isOtherAssignee,
                assigneeOtherName: form.isOtherAssignee
                    ? form.assigneeOtherName
                    : undefined,
                watcherUids: form.watcherUids,
            };

            const res = await createTask(payload);

            // The task exists now, so a milestone failure must not cause it to be created again
            try {
                for (const m of milestones) {
                    await api.post(`/api/tasks/${res.taskId}/milestones`, {
                        title: m.title, targetDate: m.targetDate, deadline: m.deadline,
                        assigneeLdapUid: m.assigneeUid || undefined,
                        assigneeName: m.assigneeName || undefined,
                    });
                }
            } catch {
                alert("Task created, but some milestones were not saved. Add them on the task page.");
            }

            navigate(`/tasks/${res.taskId}`);
        } catch (err: any) {
            setError(err?.response?.data?.message || "Failed to create task");
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="min-h-screen bg-slate-50 py-8 px-4">
            <div className="max-w-5xl mx-auto">
                {/* Header */}
                <div className="mb-8">
                    <h1 className="text-3xl font-bold text-slate-900">Create New Task</h1>
                    <p className="text-slate-500 mt-2">
                        Create, assign and monitor work efficiently.
                    </p>
                </div>

                <form onSubmit={submit} className="space-y-6">
                    {/* Basic */}
                    <div className="bg-white rounded-2xl shadow-sm border border-slate-200 p-6">
                        <h2 className="text-lg font-semibold text-slate-800 mb-5">
                            Basic Information
                        </h2>

                        <div className="space-y-5">
                            <div>
                                <label className="block text-sm font-medium text-slate-700 mb-2">
                                    Task Title *
                                </label>
                                <input
                                    value={form.title}
                                    onChange={(e) => setF({ title: e.target.value })}
                                    placeholder="Review monthly report..."
                                    className="w-full border border-slate-300 rounded-xl px-4 py-3 focus:ring-2 focus:ring-blue-500 outline-none"
                                />
                            </div>

                            <div>
                                <label className="block text-sm font-medium text-slate-700 mb-2">
                                    Description
                                </label>
                                <textarea
                                    rows={4}
                                    value={form.description}
                                    onChange={(e) => setF({ description: e.target.value })}
                                    className="w-full border border-slate-300 rounded-xl px-4 py-3 focus:ring-2 focus:ring-blue-500 outline-none"
                                />
                            </div>

                            <div className="grid md:grid-cols-2 gap-5">
                                <div>
                                    <label className="block text-sm font-medium text-slate-700 mb-2">
                                        Department
                                    </label>

                                    <select
                                        value={form.department}
                                        onChange={(e) => setF({ department: e.target.value })}
                                        className="w-full border border-slate-300 rounded-xl px-4 py-3"
                                    >
                                        <option value="">Select Department</option>

                                        {DEPARTMENTS.map((d) => (
                                            <option key={d} value={d}>
                                                {d}
                                            </option>
                                        ))}
                                    </select>
                                </div>

                                <div>
                                    <label className="block text-sm font-medium text-slate-700 mb-2">
                                        Category
                                    </label>
                                    <input
                                        value={form.category}
                                        onChange={(e) => setF({ category: e.target.value })}
                                        placeholder="Finance / HR / Audit"
                                        className="w-full border border-slate-300 rounded-xl px-4 py-3"
                                    />
                                </div>
                            </div>
                        </div>
                    </div>

                    {/* Dates */}
                    <div className="bg-white rounded-2xl shadow-sm border border-slate-200 p-6">
                        <h2 className="text-lg font-semibold text-slate-800 mb-5">
                            Schedule
                        </h2>

                        <div className="grid md:grid-cols-3 gap-5">
                            <div>
                                <label className="block text-sm mb-2 font-medium">
                                    Start Date
                                </label>
                                <input
                                    type="datetime-local"
                                    value={form.startDate}
                                    onChange={(e) => setF({ startDate: e.target.value })}
                                    className="w-full border border-slate-300 rounded-xl px-4 py-3"
                                />
                            </div>

                            <div>
                                <label className="block text-sm mb-2 font-medium">
                                    Follow Up
                                </label>
                                <input
                                    type="datetime-local"
                                    value={form.followUpDate}
                                    onChange={(e) => setF({ followUpDate: e.target.value })}
                                    className="w-full border border-slate-300 rounded-xl px-4 py-3"
                                />
                            </div>

                            <div>
                                <label className="block text-sm mb-2 font-medium">
                                    Deadline *
                                </label>
                                <input
                                    type="datetime-local"
                                    value={form.deadline}
                                    onChange={(e) => setF({ deadline: e.target.value })}
                                    className="w-full border border-slate-300 rounded-xl px-4 py-3"
                                />
                            </div>
                        </div>
                    </div>

                    <MilestoneFields
                        items={milestones}
                        deadline={form.deadline}
                        onChange={setMilestones}
                    />

                    {/* Priority */}
                    <div className="bg-white rounded-2xl shadow-sm border border-slate-200 p-6">
                        <h2 className="text-lg font-semibold text-slate-800 mb-5">
                            Priority
                        </h2>

                        <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                            {priorities.map((p) => (
                                <button
                                    key={p.value}
                                    type="button"
                                    onClick={() => setF({ priority: p.value })}
                                    className={`rounded-xl px-4 py-3 font-medium border transition ${form.priority === p.value
                                            ? `${p.color} border-transparent ring-2 ring-offset-1 ring-blue-500`
                                            : "border-slate-300 bg-white hover:bg-slate-50"
                                        }`}
                                >
                                    {p.label}
                                </button>
                            ))}
                        </div>
                    </div>

                    {/* People */}
                    <div className="bg-white rounded-2xl shadow-sm border border-slate-200 p-6">
                        <h2 className="text-lg font-semibold text-slate-800 mb-5">
                            People
                        </h2>

                        <div className="space-y-6">
                            <div>
                                <label className="block text-sm font-medium mb-2">
                                    Assign To
                                </label>

                                <AssigneePicker
                                    selectedUid={form.assigneeLdapUid}
                                    selectedName={form.assigneeName}
                                    isOther={form.isOtherAssignee}
                                    otherName={form.assigneeOtherName}
                                    onChange={(d) =>
                                        setF({
                                            assigneeLdapUid: d.uid || "",
                                            assigneeName: d.name || "",
                                            isOtherAssignee: d.isOther,
                                            assigneeOtherName: d.otherName || "",
                                        })
                                    }
                                />
                            </div>

                            <div>
                                <label className="block text-sm font-medium mb-2">
                                    Watchers / CC
                                </label>

                                <input
                                    value={watcherSearch}
                                    onChange={(e) => setWatcherSearch(e.target.value)}
                                    placeholder="Search users..."
                                    className="w-full border border-slate-300 rounded-xl px-4 py-3"
                                />
                                {watcherSearch && (
                                    <div className="mt-2 max-h-60 overflow-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
                                        {watcherLoading ? (
                                            <div className="px-4 py-3 text-sm text-slate-500">
                                                Searching...
                                            </div>
                                        ) : watcherResults.length === 0 ? (
                                            <div className="px-4 py-3 text-sm text-slate-500">
                                                No users found
                                            </div>
                                        ) : (
                                            watcherResults.map((u) => (
                                                <button
                                                    key={u.uid}
                                                    type="button"
                                                    onClick={() => {
                                                        setF({
                                                            watcherUids: [...form.watcherUids, u.uid],
                                                        });
                                                        setWatcherSearch("");
                                                    }}
                                                    className="block w-full px-4 py-3 text-left hover:bg-slate-50"
                                                >
                                                    {u.displayName}
                                                </button>
                                            ))
                                        )}
                                    </div>
                                )}

                                {form.watcherUids.length > 0 && (
                                    <div className="mt-4 flex flex-wrap gap-2">
                                        {form.watcherUids.map((uid) => {
                                            const selected =
                                                users.find((u) => u.uid === uid) ||
                                                watcherResults.find((u) => u.uid === uid);

                                            const name =
                                                selected?.displayName || uid;

                                            const initials = name
                                                .split(" ")
                                                .map((x: string[]) => x[0])
                                                .slice(0, 2)
                                                .join("")
                                                .toUpperCase();

                                            return (
                                                <div
                                                    key={uid}
                                                    className="inline-flex items-center gap-2 rounded-full bg-blue-100 px-3 py-1.5 text-sm font-medium text-blue-700"
                                                >
                                                    <div className="flex h-6 w-6 items-center justify-center rounded-full bg-blue-600 text-[10px] font-bold text-white">
                                                        {initials}
                                                    </div>

                                                    <span>{name}</span>

                                                    <button
                                                        type="button"
                                                        onClick={() =>
                                                            setF({
                                                                watcherUids:
                                                                    form.watcherUids.filter(
                                                                        (x) => x !== uid
                                                                    ),
                                                            })
                                                        }
                                                        className="ml-1 flex h-5 w-5 items-center justify-center rounded-full hover:bg-blue-200"
                                                    >
                                                        ✕
                                                    </button>
                                                </div>
                                            );
                                        })}
                                    </div>
                                )}
                            </div>
                        </div>
                    </div>

                    {/* Error */}
                    {error && (
                        <div className="bg-red-50 border border-red-200 rounded-xl px-4 py-3 text-red-700">
                            {error}
                        </div>
                    )}

                    {/* Actions */}
                    <div className="flex justify-end gap-4">
                        <button
                            type="button"
                            onClick={() => navigate("/tasks")}
                            className="px-6 py-3 rounded-xl border border-slate-300 hover:bg-white"
                        >
                            Cancel
                        </button>

                        <button
                            type="submit"
                            disabled={loading}
                            className="px-6 py-3 rounded-xl bg-blue-600 text-white font-medium hover:bg-blue-700 disabled:opacity-50"
                        >
                            {loading ? "Creating..." : "Create Task"}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};

export default TaskForm;