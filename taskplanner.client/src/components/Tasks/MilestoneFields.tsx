import React from "react";
import AssigneePicker from "../../Common/Assigneepicker";

export interface MilestoneDraft {
    key: number;
    title: string;
    targetDate: string;
    deadline: string;
    assigneeUid: string;
    assigneeName: string;
}

export const checkMilestones = (items: MilestoneDraft[], taskDeadline: string) => {
    if (items.some(m => !m.title.trim() || !m.targetDate || !m.deadline))
        return "Give every milestone a title, target date and deadline";
    if (items.some(m => m.targetDate > m.deadline || m.deadline > taskDeadline.slice(0, 10)))
        return "Use target date, then milestone deadline, then task deadline";
    return "";
};

interface Props {
    items: MilestoneDraft[];
    deadline: string;
    onChange: (items: MilestoneDraft[]) => void;
}

const box = "border border-slate-300 rounded-xl px-4 py-3";

const MilestoneFields: React.FC<Props> = ({ items, onChange }) => {
    const update = (key: number, patch: Partial<MilestoneDraft>) =>
        onChange(items.map(m => (m.key === key ? { ...m, ...patch } : m)));

    return (
        <div className="bg-white rounded-2xl shadow-sm border border-slate-200 p-6">
            <h2 className="text-lg font-semibold text-slate-800 mb-1">Milestones</h2>
            <p className="mb-5 text-sm text-slate-500">
                A milestone with a person selected becomes a task for that person.
            </p>
            {items.map(m => (
                <div key={m.key} className="mb-4 flex flex-col gap-3 md:flex-row md:items-end">
                    <label className="flex flex-1 flex-col text-xs text-slate-500">Title
                        <input className={box} maxLength={300} value={m.title}
                            onChange={e => update(m.key, { title: e.target.value })} />
                    </label>
                    <label className="flex flex-col text-xs text-slate-500">Target date
                        <input type="date" className={box} value={m.targetDate}
                            onChange={e => update(m.key, { targetDate: e.target.value })} />
                    </label>
                    <label className="flex flex-col text-xs text-slate-500">Deadline
                        <input type="date" className={box} value={m.deadline}
                            onChange={e => update(m.key, { deadline: e.target.value })} />
                    </label>
                    <div className="md:w-60">
                        <p className="text-xs text-slate-500">Assign to (optional)</p>
                        <AssigneePicker selectedUid={m.assigneeUid} selectedName={m.assigneeName}
                            onChange={d => !d.isOther && update(m.key,
                                { assigneeUid: d.uid || "", assigneeName: d.name || "" })} />
                    </div>
                    {/* Only removes a row that hasn't been saved yet */}
                    <button type="button" className="py-3 text-sm text-red-600"
                        onClick={() => onChange(items.filter(x => x.key !== m.key))}>Remove</button>
                </div>
            ))}
            <button type="button" className="rounded-xl border border-slate-300 px-4 py-2 text-sm"
                onClick={() => onChange([...items, {
                    key: Date.now(), title: "", targetDate: "", deadline: "", assigneeUid: "", assigneeName: "",
                }])}>
                + Add milestone
            </button>
        </div>
    );
};

export default MilestoneFields;