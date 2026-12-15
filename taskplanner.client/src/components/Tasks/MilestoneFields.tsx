import React from "react";

export interface MilestoneDraft {
    key: number;
    title: string;
    targetDate: string;
}

// Returns a message if a row is incomplete or past the deadline, otherwise ""
export const checkMilestones = (items: MilestoneDraft[], deadline: string) => {
    if (items.some(m => !m.title.trim() || !m.targetDate))
        return "Give every milestone a title and a target date";
    if (items.some(m => m.targetDate > deadline.slice(0, 10)))
        return "A milestone date is after the task deadline";
    return "";
};

interface Props {
    items: MilestoneDraft[];
    deadline: string;
    onChange: (items: MilestoneDraft[]) => void;
}

const MilestoneFields: React.FC<Props> = ({ items, deadline, onChange }) => {
    const update = (key: number, patch: Partial<MilestoneDraft>) =>
        onChange(items.map(m => (m.key === key ? { ...m, ...patch } : m)));

    // Stops Enter from creating the task while typing a milestone
    const noSubmit = (e: React.KeyboardEvent) => {
        if (e.key === "Enter") e.preventDefault();
    };

    return (
        <div className="bg-white rounded-2xl shadow-sm border border-slate-200 p-6">
            <h2 className="text-lg font-semibold text-slate-800 mb-5">Milestones</h2>

            <div className="space-y-3">
                {items.map((m, i) => (
                    <div key={m.key} className="flex flex-col gap-3 md:flex-row md:items-center">
                        <input
                            value={m.title}
                            maxLength={300}
                            aria-label={`Milestone ${i + 1} title`}
                            placeholder="Milestone title"
                            onKeyDown={noSubmit}
                            onChange={e => update(m.key, { title: e.target.value })}
                            className="flex-1 border border-slate-300 rounded-xl px-4 py-3"
                        />
                        <input
                            type="date"
                            value={m.targetDate}
                            max={deadline.slice(0, 10) || undefined}
                            aria-label={`Milestone ${i + 1} target date`}
                            onKeyDown={noSubmit}
                            onChange={e => update(m.key, { targetDate: e.target.value })}
                            className="border border-slate-300 rounded-xl px-4 py-3"
                        />
                        <button
                            type="button"
                            onClick={() => onChange(items.filter(x => x.key !== m.key))}
                            className="text-sm text-red-600 hover:underline"
                        >
                            Remove
                        </button>
                    </div>
                ))}
            </div>

            <button
                type="button"
                onClick={() => onChange([...items, { key: Date.now(), title: "", targetDate: "" }])}
                className="mt-4 rounded-xl border border-slate-300 px-4 py-2 text-sm font-medium hover:bg-slate-50"
            >
                + Add milestone
            </button>
        </div>
    );
};

export default MilestoneFields;