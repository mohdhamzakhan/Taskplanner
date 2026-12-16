import React, { useEffect, useState } from "react";
import type { LdapUser } from "../types";
import { getUsers } from "../services/api";

export interface WatcherRef { uid: string; name: string; }

interface Props {
    selected: WatcherRef[];
    onChange: (watchers: WatcherRef[]) => void;
}

const WatcherPicker: React.FC<Props> = ({ selected, onChange }) => {
    const [search, setSearch] = useState("");
    const [results, setResults] = useState<LdapUser[]>([]);

    useEffect(() => {
        if (!search.trim()) { setResults([]); return; }
        const timer = setTimeout(() => {
            getUsers(search).then(setResults).catch(() => setResults([]));
        }, 300);
        return () => clearTimeout(timer);
    }, [search]);

    const add = (u: LdapUser) => {
        onChange([...selected, { uid: u.uid, name: u.displayName }]);
        setSearch("");
    };

    const available = results.filter(u => !selected.some(s => s.uid === u.uid));

    return (
        <div>
            <input
                value={search}
                onChange={e => setSearch(e.target.value)}
                placeholder="Add watchers, search by name"
                aria-label="Search watchers"
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm"
            />
            {search.trim() && available.length > 0 && (
                <div className="mt-1 max-h-48 overflow-auto rounded-xl border border-slate-200 bg-white shadow-sm">
                    {available.map(u => (
                        <button key={u.uid} type="button" onClick={() => add(u)}
                            className="block w-full px-3 py-2 text-left text-sm hover:bg-slate-50">
                            {u.displayName}
                        </button>
                    ))}
                </div>
            )}
            {selected.length > 0 && (
                <div className="mt-2 flex flex-wrap gap-2">
                    {selected.map(w => (
                        <span key={w.uid}
                            className="inline-flex items-center gap-2 rounded-full bg-blue-100 px-3 py-1 text-sm text-blue-700">
                            {w.name}
                            <button type="button" aria-label={`Remove ${w.name}`}
                                onClick={() => onChange(selected.filter(x => x.uid !== w.uid))}>
                                ✕
                            </button>
                        </span>
                    ))}
                </div>
            )}
        </div>
    );
};

export default WatcherPicker;