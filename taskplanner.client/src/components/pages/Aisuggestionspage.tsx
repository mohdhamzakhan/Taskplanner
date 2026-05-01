import React, { useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import {
    acceptAiSuggestion,
    getMyChromaCollection,
    registerChromaCollection,
    scanLiveAiSuggestions
} from "../../services/api";
import { useAiScanStore } from "../../stores/useAiScanStore";
import type {
    AiTaskSuggestion,
    TaskPriority
} from "../../types";

const priorityStyles: Record<TaskPriority, string> = {
    Low: "bg-slate-100 text-slate-700",
    Medium: "bg-amber-100 text-amber-700",
    High: "bg-orange-100 text-orange-700",
    Critical: "bg-red-100 text-red-700"
};

const AiSuggestionsPage: React.FC = () => {
    const navigate = useNavigate();
    const [scanDays, setScanDays] = useState<number>(7);
    const {
        running,
        connected,
        progress,
        total,
        suggestions,
        clear
    } = useAiScanStore();

    const [collection, setCollection] =
        useState<any>(null);

    const [loading, setLoading] =
        useState(true);

    const [registering, setRegistering] =
        useState(false);

    const [accepting, setAccepting] =
        useState<string | null>(null);

    const [accepted, setAccepted] =
        useState<Set<number>>(new Set());

    const [deadlines, setDeadlines] =
        useState<Record<number, string>>(
            {}
        );

    const [regForm, setRegForm] =
        useState({
            collectionId: "",
            collectionName: "",
            userEmailHash: ""
        });

    React.useEffect(() => {
        loadCollection();
    }, []);

    const loadCollection = async () => {
        try {
            const res =
                await getMyChromaCollection();

            setCollection(res);
        } catch {
            setCollection(null);
        } finally {
            setLoading(false);
        }
    };

    const startScan =
        async () => {
            try {
                clear();

                await scanLiveAiSuggestions(scanDays);
            } catch (err: any) {
                alert(
                    err?.response
                        ?.data
                        ?.message ||
                    "Unable to start scan."
                );
            }
        };

    const handleRegister =
        async () => {
            if (
                !regForm.collectionId ||
                !regForm.collectionName
            )
                return;

            setRegistering(true);

            try {
                await registerChromaCollection(
                    regForm
                );

                await loadCollection();
            } finally {
                setRegistering(false);
            }
        };

    const handleAccept =
        async (
            item: AiTaskSuggestion,
            idx: number
        ) => {
            try {
                setAccepting(
                    item.sourceDocumentId
                );

                await acceptAiSuggestion(
                    {
                        title: item.title,
                        description:
                            item.description,
                        priority:
                            item.suggestedPriority,
                        department:
                            item.suggestedDepartment,
                        sourceDocumentId:
                            item.sourceDocumentId,
                        deadline:
                            deadlines[
                                idx
                            ]
                                ? new Date(
                                    deadlines[
                                    idx
                                    ]
                                ).toISOString()
                                : undefined
                    }
                );

                setAccepted(
                    (prev) =>
                        new Set([
                            ...prev,
                            idx
                        ])
                );
            } finally {
                setAccepting(null);
            }
        };

    const percent =
        total === 0
            ? 0
            : Math.round(
                (progress /
                    total) *
                100
            );

    const stats =
        useMemo(
            () => ({
                open:
                    suggestions.filter(
                        (_, i) =>
                            !accepted.has(
                                i
                            )
                    ).length,
                created:
                    accepted.size
            }),
            [
                suggestions,
                accepted
            ]
        );

    return (
        <div className="mx-auto max-w-7xl space-y-6 pb-10">
            {/* Hero */}
            <section className="overflow-hidden rounded-[30px] bg-gradient-to-br from-slate-950 via-slate-900 to-blue-950 p-8 text-white shadow-xl">
                <div className="flex flex-col gap-6 lg:flex-row lg:items-center lg:justify-between">
                    <div>
                        <div className="mb-3 inline-flex rounded-full bg-white/10 px-4 py-1 text-xs font-semibold tracking-wide">
                            Outlook Scan
                        </div>

                        <h1 className="text-4xl font-bold">
                            AI Suggestions
                        </h1>

                        <p className="mt-3 max-w-2xl text-sm text-slate-300">
                            Convert business
                            emails into live
                            actionable tasks
                            using AI powered
                            extraction.
                        </p>
                    </div>

                    <div className="grid grid-cols-2 gap-3">
                        <StatCard
                            title="Open"
                            value={
                                stats.open
                            }
                        />
                        <StatCard
                            title="Created"
                            value={
                                stats.created
                            }
                        />
                        <StatCard
                            title="Processed"
                            value={
                                progress
                            }
                        />
                        <StatCard
                            title="Connected"
                            value={
                                connected
                                    ? "Yes"
                                    : "No"
                            }
                        />
                    </div>
                </div>
            </section>

            {/* Connection */}
            <section className="rounded-[30px] border border-slate-200 bg-white p-6 shadow-sm">
                {loading ? (
                    <p className="text-sm text-slate-500">
                        Checking
                        collection...
                    </p>
                ) : collection ? (
                    <div className="flex flex-col gap-5 lg:flex-row lg:items-center lg:justify-between">
                        <div>
                            <div className="flex items-center gap-3">
                                <div
                                    className={`h-3 w-3 rounded-full ${connected
                                        ? "bg-emerald-500"
                                        : "bg-red-500"
                                        }`}
                                />

                                <h2 className="text-xl font-bold text-slate-900">
                                    Connected
                                    to Chroma
                                </h2>
                            </div>

                            <p className="mt-1 text-sm text-slate-500">
                                {
                                    collection.collectionName
                                }
                            </p>
                        </div>

                        <div className="flex gap-3">
                            <button
                                onClick={() =>
                                    navigate(
                                        "/tasks"
                                    )
                                }
                                className="rounded-2xl border border-slate-300 px-5 py-3 text-sm font-semibold text-slate-700 hover:bg-slate-50"
                            >
                                Tasks
                            </button>

                                <div className="flex items-center gap-3">
                                    <div className="flex items-center gap-2 rounded-2xl border border-slate-200 bg-slate-50 px-4 py-3">
                                        <input
                                            type="number"
                                            min={1}
                                            max={90}
                                            value={scanDays}
                                            onChange={(e) => setScanDays(Number(e.target.value))}
                                            className="w-12 bg-transparent text-center text-sm font-semibold text-slate-800 outline-none"
                                        />
                                        <span className="text-sm text-slate-500">days</span>
                                    </div>

                                    <button
                                        onClick={startScan}
                                        disabled={running}
                                        className="rounded-2xl bg-blue-600 px-6 py-3 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50"
                                    >
                                        {running ? "Scanning..." : "Scan Emails"}
                                    </button>
                                </div>

                        </div>
                    </div>
                ) : (
                    <div className="grid gap-4 md:grid-cols-2">
                        <Input
                            label="Collection ID"
                            value={
                                regForm.collectionId
                            }
                            onChange={(
                                e: any
                            ) =>
                                setRegForm(
                                    (
                                        p
                                    ) => ({
                                        ...p,
                                        collectionId:
                                            e
                                                .target
                                                .value
                                    })
                                )
                            }
                        />

                        <Input
                            label="Collection Name"
                            value={
                                regForm.collectionName
                            }
                            onChange={(
                                e: any
                            ) =>
                                setRegForm(
                                    (
                                        p
                                    ) => ({
                                        ...p,
                                        collectionName:
                                            e
                                                .target
                                                .value
                                    })
                                )
                            }
                        />

                        <div className="md:col-span-2">
                            <Input
                                label="User Email Hash"
                                value={
                                    regForm.userEmailHash
                                }
                                onChange={(
                                    e: any
                                ) =>
                                    setRegForm(
                                        (
                                            p
                                        ) => ({
                                            ...p,
                                            userEmailHash:
                                                e
                                                    .target
                                                    .value
                                        })
                                    )
                                }
                            />
                        </div>

                        <div className="md:col-span-2">
                            <button
                                onClick={
                                    handleRegister
                                }
                                disabled={
                                    registering
                                }
                                className="rounded-2xl bg-blue-600 px-5 py-3 text-sm font-semibold text-white"
                            >
                                {registering
                                    ? "Registering..."
                                    : "Register Collection"}
                            </button>
                        </div>
                    </div>
                )}
            </section>

            {/* Progress */}
            {running && (
                <section className="rounded-[30px] border border-blue-200 bg-white p-6 shadow-sm">
                    <div className="mb-4 flex items-center justify-between">
                        <div>
                            <h3 className="text-xl font-bold text-slate-900">
                                Live Scan In
                                Progress
                            </h3>

                            <p className="text-sm text-slate-500">
                                AI is reading
                                recent emails.
                            </p>
                        </div>

                        <div className="rounded-2xl bg-blue-50 px-4 py-2 text-sm font-bold text-blue-700">
                            {percent}%
                        </div>
                    </div>

                    <div className="h-4 overflow-hidden rounded-full bg-slate-100">
                        <div
                            className="h-full rounded-full bg-gradient-to-r from-blue-500 via-indigo-500 to-violet-500 transition-all duration-500"
                            style={{
                                width: `${percent}%`
                            }}
                        />
                    </div>

                    <div className="mt-3 flex justify-between text-sm text-slate-500">
                        <span>
                            {
                                progress
                            }{" "}
                            processed
                        </span>

                        <span>
                            {total}{" "}
                            total
                        </span>
                    </div>
                </section>
            )}

            {/* Suggestions */}
            <section className="space-y-4">
                {suggestions.map(
                    (item, i) => (
                        <div
                            key={`${item.sourceDocumentId}-${i}`}
                            className={`rounded-[30px] border p-6 shadow-sm ${accepted.has(
                                i
                            )
                                ? "border-emerald-200 bg-emerald-50"
                                : "border-slate-200 bg-white"
                                }`}
                        >
                            <div className="flex flex-col gap-5 lg:flex-row lg:justify-between">
                                <div className="space-y-4">
                                    <div className="flex flex-wrap gap-2">
                                        <Tag color="violet">
                                            AI
                                        </Tag>

                                        <span
                                            className={`rounded-full px-3 py-1 text-xs font-semibold ${priorityStyles[item.suggestedPriority]}`}
                                        >
                                            {
                                                item.suggestedPriority
                                            }
                                        </span>

                                        {item.suggestedDepartment && (
                                            <Tag color="slate">
                                                {
                                                    item.suggestedDepartment
                                                }
                                            </Tag>
                                        )}
                                    </div>

                                    <h3 className="text-2xl font-bold text-slate-900">
                                        {
                                            item.title
                                        }
                                    </h3>

                                    <p className="text-sm leading-6 text-slate-600">
                                        {
                                            item.description
                                        }
                                    </p>

                                    <div className="rounded-2xl bg-slate-50 p-4 text-sm italic text-slate-500">
                                        {
                                            item.sourceText
                                        }
                                    </div>
                                </div>

                                {!accepted.has(
                                    i
                                ) ? (
                                    <div className="w-full space-y-3 lg:w-80">
                                        <label className="text-sm font-semibold text-slate-700">
                                            Deadline
                                        </label>

                                        <input
                                            type="datetime-local"
                                            value={
                                                deadlines[
                                                i
                                                ] ||
                                                ""
                                            }
                                            onChange={(
                                                e
                                            ) =>
                                                setDeadlines(
                                                    (
                                                        p
                                                    ) => ({
                                                        ...p,
                                                        [i]:
                                                            e
                                                                .target
                                                                .value
                                                    })
                                                )
                                            }
                                            className="w-full rounded-2xl border border-slate-300 px-4 py-3 text-sm"
                                        />

                                        <button
                                            onClick={() =>
                                                handleAccept(
                                                    item,
                                                    i
                                                )
                                            }
                                            disabled={
                                                !deadlines[
                                                i
                                                ] ||
                                                accepting ===
                                                item.sourceDocumentId
                                            }
                                            className="w-full rounded-2xl bg-blue-600 px-5 py-3 text-sm font-semibold text-white disabled:opacity-50"
                                        >
                                            {accepting ===
                                                item.sourceDocumentId
                                                ? "Creating..."
                                                : "Create Task"}
                                        </button>
                                    </div>
                                ) : (
                                    <div className="rounded-2xl bg-emerald-100 px-5 py-3 text-sm font-semibold text-emerald-700">
                                        Created ✓
                                    </div>
                                )}
                            </div>
                        </div>
                    )
                )}
            </section>

            {!running &&
                suggestions.length ===
                0 &&
                collection && (
                    <section className="rounded-[30px] border border-dashed border-slate-300 bg-white px-6 py-20 text-center shadow-sm">
                        <div className="text-6xl">
                            ✨
                        </div>

                        <h3 className="mt-5 text-2xl font-bold text-slate-900">
                            No Suggestions
                        </h3>

                        <p className="mt-2 text-sm text-slate-500">
                            Start scan to
                            generate AI
                            tasks.
                        </p>
                    </section>
                )}
        </div>
    );
};

const Input = ({
    label,
    value,
    onChange
}: any) => (
    <div>
        <label className="mb-2 block text-sm font-semibold text-slate-700">
            {label}
        </label>

        <input
            value={value}
            onChange={onChange}
            className="w-full rounded-2xl border border-slate-300 px-4 py-3 text-sm"
        />
    </div>
);

const Tag = ({
    children,
    color
}: any) => {
    const map: any = {
        violet:
            "bg-violet-100 text-violet-700",
        slate:
            "bg-slate-100 text-slate-700"
    };

    return (
        <span
            className={`rounded-full px-3 py-1 text-xs font-semibold ${map[color]}`}
        >
            {children}
        </span>
    );
};

const StatCard = ({
    title,
    value
}: any) => (
    <div className="rounded-2xl border border-white/10 bg-white/10 px-4 py-4 backdrop-blur">
        <p className="text-xs uppercase tracking-wide text-slate-300">
            {title}
        </p>

        <p className="mt-2 text-2xl font-bold text-white">
            {value}
        </p>
    </div>
);

export default AiSuggestionsPage;