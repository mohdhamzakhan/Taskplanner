import React, { useEffect, useRef } from "react";
import * as signalR from "@microsoft/signalr";
import { useAiScanStore } from "../stores/useAiScanStore";
import { getMyChromaCollection, scanLiveAiSuggestions } from "../services/api";  // ← add imports

const AiScanProvider = ({ children }: any) => {
    const ref = useRef<signalR.HubConnection | null>(null);
    const BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5022';

    const {
        setConnected,
        start,
        update,
        stop,
        addSuggestion,
        running              // ← add this
    } = useAiScanStore();

    useEffect(() => {
        if (ref.current) return;

        const conn = new signalR.HubConnectionBuilder()
            .withUrl(`${BASE_URL}/hubs/ai`, {
                accessTokenFactory: () => {
                    try {
                        const raw = localStorage.getItem("tp_auth_user");
                        if (!raw) return "";

                        return JSON.parse(raw)?.token ?? "";
                    } catch {
                        return "";
                    }
                }
            })
            .withAutomaticReconnect()
            .build();

        conn.on("Started", start);
        conn.on("Progress", update);
        conn.on("Suggestion", addSuggestion);
        conn.on("Completed", stop);
        conn.on("Error", stop);

        conn.onclose(() => {
            setConnected(false);
            stop();
        });

        conn.start()
            .then(async () => {
                setConnected(true);

                // ← Auto-start scan after connection if not already running
                if (!running) {
                    try {
                        const collection = await getMyChromaCollection();

                        if (collection) {
                            const savedDays = localStorage.getItem("ai_scan_days");
                            const days = savedDays ? Number(savedDays) : 1;
                            await scanLiveAiSuggestions(days);
                        }
                    } catch {
                        // No collection registered yet, skip silently
                    }
                }
            })
            .catch(() => setConnected(false));

        ref.current = conn;
    }, []);

    return children;
};

export default AiScanProvider;