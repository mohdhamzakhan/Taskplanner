import { create } from "zustand";
import type { AiTaskSuggestion } from "../types";

interface AiScanState {
    running: boolean;
    connected: boolean;
    progress: number;
    total: number;
    suggestions: AiTaskSuggestion[];

    setConnected: (v: boolean) => void;
    start: (total: number) => void;
    update: (done: number, total: number) => void;
    stop: () => void;
    clear: () => void;
    addSuggestion: (item: AiTaskSuggestion) => void;
}

export const useAiScanStore = create<AiScanState>((set) => ({
    running: false,
    connected: false,
    progress: 0,
    total: 0,
    suggestions: [],

    setConnected: (v) => set({ connected: v }),

    start: (total) => set({
        running: true,
        progress: 0,
        total,
        suggestions: []
    }),

    update: (progress, total) => set({
        progress,
        total
    }),

    stop: () => set({
        running: false
    }),

    clear: () => set({
        progress: 0,
        total: 0,
        suggestions: []
    }),

    addSuggestion: (item) =>
        set((state) => ({
            suggestions: state.suggestions.some(
                x => x.sourceDocumentId === item.sourceDocumentId
            )
                ? state.suggestions
                : [item, ...state.suggestions]
        }))
}));