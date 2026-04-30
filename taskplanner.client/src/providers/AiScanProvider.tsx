import React, { useEffect, useRef } from "react";
import * as signalR from "@microsoft/signalr";
import { useAiScanStore } from "../stores/useAiScanStore";

const AiScanProvider = ({ children }: any) => {
    const ref = useRef<signalR.HubConnection | null>(null);
    const BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5022';

    const {
        setConnected,
        start,
        update,
        stop,
        addSuggestion
    } = useAiScanStore();

    useEffect(() => {
        if (ref.current) return;

        const conn = new signalR.HubConnectionBuilder()
            .withUrl(`${BASE_URL}/hubs/ai`, {
                accessTokenFactory: () => {
                    const raw =
                        localStorage.getItem("tp_auth_user");

                    return raw
                        ? JSON.parse(raw).token
                        : "";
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
            .then(() => setConnected(true))
            .catch(() => setConnected(false));

        ref.current = conn;
    }, []);

    return children;
};

export default AiScanProvider;