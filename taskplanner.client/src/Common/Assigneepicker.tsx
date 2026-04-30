import React, {
    useState,
    useEffect,
    useRef,
} from "react";
import type { LdapUser } from "../../types";
import { getUsers } from "../services/api";

interface AssigneePickerProps {
    selectedUid?: string;
    selectedName?: string;
    isOther?: boolean;
    otherName?: string;
    onChange: (data: {
        uid?: string;
        name?: string;
        isOther: boolean;
        otherName?: string;
    }) => void;
}

const AssigneePicker: React.FC<
    AssigneePickerProps
> = ({
    selectedUid,
    selectedName,
    isOther,
    otherName,
    onChange,
}) => {
        const [users, setUsers] = useState<
            LdapUser[]
        >([]);

        const [search, setSearch] =
            useState("");

        const [open, setOpen] =
            useState(false);

        const [loading, setLoading] =
            useState(false);

        const [otherInput, setOtherInput] =
            useState(otherName || "");

        const dropdownRef =
            useRef<HTMLDivElement>(null);

        useEffect(() => {
            const handler = (
                e: MouseEvent
            ) => {
                if (
                    dropdownRef.current &&
                    !dropdownRef.current.contains(
                        e.target as Node
                    )
                ) {
                    setOpen(false);
                }
            };

            document.addEventListener(
                "mousedown",
                handler
            );

            return () =>
                document.removeEventListener(
                    "mousedown",
                    handler
                );
        }, []);

        useEffect(() => {
            const timer = setTimeout(
                async () => {
                    setLoading(true);

                    try {
                        const result =
                            await getUsers(
                                search ||
                                undefined
                            );

                        setUsers(result);
                    } catch {
                        setUsers([]);
                    } finally {
                        setLoading(false);
                    }
                },
                300
            );

            return () =>
                clearTimeout(timer);
        }, [search]);

        const initials = (
            name: string
        ) =>
            name
                .split(" ")
                .map((w) => w[0])
                .slice(0, 2)
                .join("")
                .toUpperCase();

        const displayValue = isOther
            ? otherInput ||
            "Others"
            : selectedName ||
            "Select assignee";

        const handleSelect = (
            user: LdapUser
        ) => {
            onChange({
                uid: user.uid,
                name: user.displayName,
                isOther: false,
            });

            setSearch("");
            setOpen(false);
        };

        const handleOther = () => {
            onChange({
                isOther: true,
                otherName:
                    otherInput,
            });

            setOpen(false);
        };

        const handleOtherName = (
            val: string
        ) => {
            setOtherInput(val);

            onChange({
                isOther: true,
                otherName: val,
            });
        };

        return (
            <div
                className="relative"
                ref={dropdownRef}
            >
                {/* Trigger */}
                <button
                    type="button"
                    onClick={() =>
                        setOpen(
                            (p) => !p
                        )
                    }
                    className="flex w-full items-center justify-between rounded-2xl border border-slate-300 bg-white px-4 py-3 text-left shadow-sm transition hover:border-blue-400 focus:outline-none"
                >
                    <span
                        className={`text-sm ${selectedUid ||
                                isOther
                                ? "text-slate-800"
                                : "text-slate-400"
                            }`}
                    >
                        {displayValue}
                    </span>

                    <svg
                        className={`h-5 w-5 text-slate-400 transition ${open
                                ? "rotate-180"
                                : ""
                            }`}
                        fill="none"
                        stroke="currentColor"
                        strokeWidth="2"
                        viewBox="0 0 24 24"
                    >
                        <path
                            strokeLinecap="round"
                            strokeLinejoin="round"
                            d="M19 9l-7 7-7-7"
                        />
                    </svg>
                </button>

                {/* Dropdown */}
                {open && (
                    <div className="absolute left-0 right-0 top-full z-50 mt-2 overflow-hidden rounded-3xl border border-slate-200 bg-white shadow-2xl">
                        {/* Search */}
                        <div className="border-b border-slate-100 p-3">
                            <input
                                autoFocus
                                value={search}
                                onChange={(e) =>
                                    setSearch(
                                        e.target
                                            .value
                                    )
                                }
                                placeholder="Search users..."
                                className="w-full rounded-2xl border border-slate-300 px-4 py-2.5 text-sm outline-none focus:border-blue-500"
                            />
                        </div>

                        {/* List */}
                        <div className="max-h-72 overflow-y-auto">
                            {loading && (
                                <div className="px-4 py-4 text-sm text-slate-500">
                                    Loading...
                                </div>
                            )}

                            {!loading &&
                                users.map(
                                    (
                                        user
                                    ) => (
                                        <button
                                            key={
                                                user.uid
                                            }
                                            type="button"
                                            onClick={() =>
                                                handleSelect(
                                                    user
                                                )
                                            }
                                            className={`flex w-full items-center gap-3 px-4 py-3 text-left transition hover:bg-slate-50 ${selectedUid ===
                                                    user.uid
                                                    ? "bg-blue-50"
                                                    : ""
                                                }`}
                                        >
                                            <div className="flex h-10 w-10 items-center justify-center rounded-full bg-blue-100 text-xs font-bold text-blue-700">
                                                {initials(
                                                    user.displayName
                                                )}
                                            </div>

                                            <div className="flex-1">
                                                <div className="text-sm font-semibold text-slate-800">
                                                    {
                                                        user.displayName
                                                    }
                                                </div>

                                                {user.department && (
                                                    <div className="text-xs text-slate-400">
                                                        {
                                                            user.department
                                                        }
                                                    </div>
                                                )}
                                            </div>

                                            {selectedUid ===
                                                user.uid && (
                                                    <svg
                                                        className="h-5 w-5 text-blue-600"
                                                        fill="none"
                                                        stroke="currentColor"
                                                        strokeWidth="2.5"
                                                        viewBox="0 0 24 24"
                                                    >
                                                        <path
                                                            strokeLinecap="round"
                                                            strokeLinejoin="round"
                                                            d="M5 13l4 4L19 7"
                                                        />
                                                    </svg>
                                                )}
                                        </button>
                                    )
                                )}

                            {/* Others */}
                            <button
                                type="button"
                                onClick={
                                    handleOther
                                }
                                className={`flex w-full items-center gap-3 border-t border-slate-100 px-4 py-3 text-left transition hover:bg-slate-50 ${isOther
                                        ? "bg-violet-50"
                                        : ""
                                    }`}
                            >
                                <div className="flex h-10 w-10 items-center justify-center rounded-full bg-violet-100 text-violet-700">
                                    +
                                </div>

                                <div className="flex-1">
                                    <div className="text-sm font-semibold text-slate-800">
                                        Others
                                    </div>

                                    <div className="text-xs text-slate-400">
                                        Not in
                                        directory
                                    </div>
                                </div>

                                {isOther && (
                                    <svg
                                        className="h-5 w-5 text-violet-600"
                                        fill="none"
                                        stroke="currentColor"
                                        strokeWidth="2.5"
                                        viewBox="0 0 24 24"
                                    >
                                        <path
                                            strokeLinecap="round"
                                            strokeLinejoin="round"
                                            d="M5 13l4 4L19 7"
                                        />
                                    </svg>
                                )}
                            </button>
                        </div>
                    </div>
                )}

                {/* Other Input */}
                {isOther && (
                    <input
                        value={otherInput}
                        onChange={(e) =>
                            handleOtherName(
                                e.target
                                    .value
                            )
                        }
                        placeholder="Enter person's name"
                        className="mt-3 w-full rounded-2xl border border-violet-300 bg-violet-50 px-4 py-3 text-sm outline-none focus:border-violet-500"
                    />
                )}
            </div>
        );
    };

export default AssigneePicker;