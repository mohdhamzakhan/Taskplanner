import { create } from "zustand";
import type { AiTaskSuggestion } from "../types";

interface AiScanState {
    running: boolean;
    connected: boolean;
    progress: number;
    total: number;
    suggestions: AiTaskSuggestion[];
    processedIds: Set<string>;
    setConnected: (v: boolean) => void;
    start: (total: number) => void;
    update: (done: number, total: number) => void;
    stop: () => void;
    addSuggestion: (s: AiTaskSuggestion) => void;
    clear: () => void;
}

export const useAiScanStore = create<AiScanState>((set) => ({
    running: localStorage.getItem("ai_scan_running") === "true",
    connected: false,
    progress: 0,
    total: 0,

    suggestions: (() => {
        const saved = localStorage.getItem("ai_suggestions");
        return saved ? JSON.parse(saved) : [];
    })(),

    processedIds: new Set(),

    setConnected: (v) => set({ connected: v }),

    start: (total) => {
        localStorage.setItem("ai_scan_running", "true");
        localStorage.removeItem("ai_suggestions");
        localStorage.removeItem("ai_accepted_ids");
        set({
            running: true,
            progress: 0,
            total,
            suggestions: [],
            processedIds: new Set(),
        });
    },

    update: (done, total) => set({ progress: done, total }),

    addSuggestion: (s) => set((state) => {
        if (state.processedIds.has(s.sourceDocumentId))
            return state;

        const updated = [...state.suggestions, s];
        localStorage.setItem("ai_suggestions", JSON.stringify(updated));

        return {
            suggestions: updated,
            processedIds: new Set([...state.processedIds, s.sourceDocumentId]),
        };
    }),

    stop: () => {
        localStorage.removeItem("ai_scan_running");
        set({
            running: false,
            processedIds: new Set(),
        });
    },

    clear: () => {
        localStorage.removeItem("ai_scan_running");
        localStorage.removeItem("ai_suggestions");      // ← was missing
        localStorage.removeItem("ai_accepted_ids");     // ← was missing
        set({
            suggestions: [],
            progress: 0,
            total: 0,
            processedIds: new Set(),
        });
    },
}));