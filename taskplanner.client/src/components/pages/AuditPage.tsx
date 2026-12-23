// New file: taskplanner.client/src/components/pages/AuditPage.tsx
import React, { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { format } from "date-fns";
import { api } from "../../services/api";

interface Entry {
    auditLogId?: string; auditTrailId?: string;
    userUid: string; userName?: string; createdAt: string;
    action?: string; path?: string; statusCode?: number; ipAddress?: string;
    entityName?: string; operation?: string; taskId?: string; changes?: string;
}

const box = "rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm";
const show = (v: unknown) => (v === null || v === undefined || v === "" ? "empty" : String(v));

const Changes: React.FC<{ json: string }> = ({ json }) => {
    const data = JSON.parse(json) as Record<string, { old: unknown; new: unknown }>;
    return (
        <details>
            <summary className="cursor-pointer text-blue-600">
                {Object.keys(data).length} fields
            </summary>
            <dl className="mt-2 space-y-2">
                {Object.entries(data).map(([field, v]) => (
                    <div key={field}>
                        <dt className="font-semibold text-slate-700">{field}</dt>
                        <dd className="break-all">
                            <span className="rounded bg-red-50 px-1 text-red-700 line-through">{show(v.old)}</span>
                            {" to "}
                            <span className="rounded bg-green-50 px-1 text-green-700">{show(v.new)}</span>
                        </dd>
                    </div>
                ))}
            </dl>
        </details>
    );
};

const AuditPage: React.FC = () => {
    const [params, setParams] = useSearchParams();
    const taskId = params.get("task");
    const [tab, setTab] = useState<"logs" | "trails">(taskId ? "trails" : "logs");
    const [user, setUser] = useState("");
    const [page, setPage] = useState(1);
    const [rows, setRows] = useState<Entry[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        let current = true;
        setLoading(true);
        setError("");
        const timer = setTimeout(() => {
            api.get<Entry[]>(`/api/audit/${tab}`, {
                params: { page, user: user.trim() || undefined, taskId: tab === "trails" ? taskId : undefined },
            })
                .then(r => { if (current) setRows(r.data); })
                .catch(e => {
                    if (!current) return;
                    setRows([]);
                    setError(e?.response?.data?.message || "Could not load the history. Try again.");
                })
                .finally(() => { if (current) setLoading(false); });
        }, 300);
        return () => { current = false; clearTimeout(timer); };
    }, [tab, page, user, taskId]);

    const heads = tab === "logs"
        ? ["When", "User", "Action", "Request", "Result", "IP address"]
        : ["When", "User", "Change", "Record", "Details"];

    return (
        <div className="space-y-5">
            <h1 className="text-3xl font-bold text-slate-900">Audit history</h1>

            <div className="flex flex-wrap items-center gap-3">
                {([["logs", "Activity log"], ["trails", "Data changes"]] as const).map(([key, label]) => (
                    <button key={key} aria-pressed={tab === key}
                        onClick={() => { setTab(key); setPage(1); setRows([]); }}
                        className={`rounded-xl px-4 py-2 text-sm font-semibold ${tab === key
                            ? "bg-blue-600 text-white" : "border border-slate-200 bg-white text-slate-700"}`}>
                        {label}
                    </button>
                ))}
                <input className={box} placeholder="User ID (admins only)" aria-label="Filter by user ID"
                    value={user} onChange={e => { setUser(e.target.value); setPage(1); }} />
                {taskId && tab === "trails" && (
                    <button className="text-sm text-blue-600" onClick={() => { setParams({}); setPage(1); }}>
                        Show all tasks
                    </button>
                )}
            </div>

            {error && <p className="text-sm text-red-600">{error}</p>}

            <div className="overflow-x-auto rounded-2xl border border-slate-200 bg-white">
                <table className="w-full text-left text-sm">
                    <thead className="bg-slate-100 text-slate-500">
                        <tr>{heads.map(h => <th key={h} className="p-3">{h}</th>)}</tr>
                    </thead>
                    <tbody>
                        {(loading || rows.length === 0) ? (
                            <tr><td colSpan={heads.length} className="p-8 text-center text-slate-400">
                                {loading ? "Loading..." : "No history found."}
                            </td></tr>
                        ) : rows.map(r => (
                            <tr key={r.auditLogId ?? r.auditTrailId} className="border-t align-top">
                                <td className="whitespace-nowrap p-3">
                                    {format(new Date(r.createdAt), "dd MMM yyyy HH:mm:ss")}
                                </td>
                                <td className="p-3">{r.userName || r.userUid}</td>
                                {tab === "logs" ? (
                                    <>
                                        <td className="p-3 font-semibold">{r.action}</td>
                                        <td className="break-all p-3 text-slate-500">{r.path}</td>
                                        <td className={`p-3 ${(r.statusCode ?? 0) >= 400 ? "text-red-600" : "text-green-700"}`}>
                                            {(r.statusCode ?? 0) >= 400 ? "Failed" : "Success"} ({r.statusCode})
                                        </td>
                                        <td className="p-3 text-slate-500">{r.ipAddress}</td>
                                    </>
                                ) : (
                                    <>
                                        <td className="p-3 font-semibold">{r.operation}</td>
                                        <td className="p-3">
                                            {r.taskId
                                                ? <Link className="text-blue-600 hover:underline" to={`/tasks/${r.taskId}`}>{r.entityName}</Link>
                                                : r.entityName}
                                        </td>
                                        <td className="p-3">{r.changes && <Changes json={r.changes} />}</td>
                                    </>
                                )}
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>

            <div className="flex items-center gap-3">
                <button className={`${box} disabled:opacity-40`} disabled={page === 1}
                    onClick={() => setPage(page - 1)}>Previous</button>
                <span className="text-sm text-slate-500">Page {page}</span>
                <button className={`${box} disabled:opacity-40`} disabled={rows.length < 50}
                    onClick={() => setPage(page + 1)}>Next</button>
            </div>
        </div>
    );
};

export default AuditPage;