import React from "react";
import { format } from "date-fns";
import type { DelegationStep } from "../types";

interface Props {
    chain: DelegationStep[];
    originalAssigneeName: string;
    onClose: () => void;
}

const DelegationChainModal: React.FC<Props> = ({
    chain,
    originalAssigneeName,
    onClose,
}) => {
    const initials = (name: string) =>
        name
            .split(" ")
            .map((w) => w[0])
            .slice(0, 2)
            .join("")
            .toUpperCase();

    const colors = [
        "blue",
        "violet",
        "amber",
        "emerald",
        "red",
    ];

    return (
        <div
            onClick={onClose}
            className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 p-4 backdrop-blur-sm"
        >
            <div
                onClick={(e) => e.stopPropagation()}
                className="w-full max-w-2xl overflow-hidden rounded-3xl border border-slate-200 bg-white shadow-2xl"
            >
                {/* Header */}
                <div className="border-b border-slate-100 bg-gradient-to-r from-blue-50 via-white to-white px-6 py-5">
                    <div className="flex items-start justify-between gap-4">
                        <div>
                            <h2 className="text-xl font-bold text-slate-900">
                                Delegation Chain
                            </h2>

                            <p className="mt-1 text-sm text-slate-500">
                                Full assignment history for this task
                            </p>
                        </div>

                        <button
                            onClick={onClose}
                            className="rounded-2xl bg-white p-2 text-slate-500 shadow-sm hover:bg-slate-50 hover:text-slate-700"
                        >
                            <svg
                                className="h-5 w-5"
                                fill="none"
                                stroke="currentColor"
                                strokeWidth="2"
                                viewBox="0 0 24 24"
                            >
                                <path
                                    strokeLinecap="round"
                                    strokeLinejoin="round"
                                    d="M6 18L18 6M6 6l12 12"
                                />
                            </svg>
                        </button>
                    </div>
                </div>

                {/* Body */}
                <div className="max-h-[70vh] overflow-y-auto px-6 py-6">
                    {chain.length === 0 ? (
                        <div className="rounded-3xl border border-slate-200 bg-slate-50 p-8 text-center">
                            <p className="text-sm font-medium text-slate-500">
                                No delegations yet
                            </p>

                            <p className="mt-2 text-sm text-slate-400">
                                Task is still with the original assignee.
                            </p>
                        </div>
                    ) : (
                        <div className="space-y-1">
                            {/* Original */}
                            <TimelineStep
                                label="Originally Assigned To"
                                name={originalAssigneeName}
                                initials={initials(originalAssigneeName)}
                                color="blue"
                                isFirst
                            />

                            {/* Chain */}
                            {chain.map((step, index) => (
                                <TimelineStep
                                    key={index}
                                    label={`Delegated by ${step.fromName}`}
                                    name={step.displayToName}
                                    initials={initials(
                                        step.displayToName || "?"
                                    )}
                                    date={step.delegatedAt}
                                    notes={step.notes}
                                    isOther={step.isOtherAssignee}
                                    color={
                                        colors[
                                        (index + 1) %
                                        colors.length
                                        ]
                                    }
                                    isLast={
                                        index ===
                                        chain.length - 1
                                    }
                                />
                            ))}
                        </div>
                    )}
                </div>

                {/* Footer */}
                <div className="border-t border-slate-100 bg-slate-50 px-6 py-4">
                    <div className="flex justify-end">
                        <button
                            onClick={onClose}
                            className="rounded-2xl bg-slate-900 px-5 py-2 text-sm font-semibold text-white hover:bg-slate-800"
                        >
                            Close
                        </button>
                    </div>
                </div>
            </div>
        </div>
    );
};

const TimelineStep: React.FC<{
    label: string;
    name: string;
    initials: string;
    color: string;
    date?: string;
    notes?: string;
    isOther?: boolean;
    isFirst?: boolean;
    isLast?: boolean;
}> = ({
    label,
    name,
    initials,
    color,
    date,
    notes,
    isOther,
    isFirst,
    isLast,
}) => {
        const colorMap: Record<string, string> = {
            blue: "bg-blue-100 text-blue-700 border-blue-300",
            violet:
                "bg-violet-100 text-violet-700 border-violet-300",
            amber:
                "bg-amber-100 text-amber-700 border-amber-300",
            emerald:
                "bg-emerald-100 text-emerald-700 border-emerald-300",
            red: "bg-red-100 text-red-700 border-red-300",
        };

        return (
            <div className="flex gap-4">
                {/* Timeline */}
                <div className="flex w-12 flex-col items-center">
                    <div
                        className={`flex h-10 w-10 items-center justify-center rounded-full border-2 text-xs font-bold ${colorMap[color]}`}
                    >
                        {isFirst ? (
                            <svg
                                className="h-5 w-5"
                                fill="none"
                                stroke="currentColor"
                                strokeWidth="2.2"
                                viewBox="0 0 24 24"
                            >
                                <path
                                    strokeLinecap="round"
                                    strokeLinejoin="round"
                                    d="M20 21v-2a4 4 0 00-4-4H8a4 4 0 00-4 4v2"
                                />
                                <circle
                                    cx="12"
                                    cy="7"
                                    r="4"
                                />
                            </svg>
                        ) : (
                            initials
                        )}
                    </div>

                    {!isLast && (
                        <div className="my-1 w-0.5 flex-1 rounded-full bg-slate-200" />
                    )}
                </div>

                {/* Content */}
                <div className="flex-1 pb-8">
                    <p className="text-[11px] font-semibold uppercase tracking-wider text-slate-400">
                        {label}
                    </p>

                    <div className="mt-1 flex flex-wrap items-center gap-2">
                        <h3 className="text-base font-bold text-slate-900">
                            {name}
                        </h3>

                        {isOther && (
                            <span className="rounded-full bg-slate-100 px-2.5 py-1 text-[11px] font-semibold text-slate-600">
                                External
                            </span>
                        )}
                    </div>

                    {date && (
                        <p className="mt-1 text-xs text-slate-400">
                            {format(
                                new Date(date),
                                "dd MMM yyyy, HH:mm"
                            )}
                        </p>
                    )}

                    {notes && (
                        <div className="mt-3 rounded-2xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm italic text-slate-600">
                            "{notes}"
                        </div>
                    )}
                </div>
            </div>
        );
    };

export default DelegationChainModal;