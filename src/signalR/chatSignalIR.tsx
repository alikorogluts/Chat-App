import { useEffect, useRef } from "react";
import * as signalR from "@microsoft/signalr";
import type { Message } from "../Models/types";
import { apiConfig } from "../connection";
import playNotificationSound from "../utils/playNotificationSound";

/** Keep one authenticated connection per user; render changes only update callbacks. */
export const useSignalR = (
    userId: string,
    onReceiveMessage: (message: Message) => void,
    updateOrDeleteMessage: (messageId: number, newText?: string) => void,
    onReconnect: () => void,
) => {
    const callbacks = useRef({ onReceiveMessage, updateOrDeleteMessage, onReconnect });
    callbacks.current = { onReceiveMessage, updateOrDeleteMessage, onReconnect };

    useEffect(() => {
        if (!userId) return;
        let disposed = false;
        let retry: ReturnType<typeof setTimeout> | undefined;
        const connection = new signalR.HubConnectionBuilder()
            .withUrl(apiConfig.connectionString + "chatHub", { withCredentials: true })
            .withAutomaticReconnect()
            .build();

        connection.on("ReceiveMessage", (message: Message) => {
            if (disposed) return;
            playNotificationSound("coming");
            callbacks.current.onReceiveMessage(message);
        });
        connection.on("ReceiveDeletedMessage", (messageId: number) => {
            if (!disposed && messageId) callbacks.current.updateOrDeleteMessage(messageId);
        });
        connection.on("ReceiveUpdatedMessage", (message: { messageId: number; text: string }) => {
            if (!disposed && message) callbacks.current.updateOrDeleteMessage(message.messageId, message.text);
        });
        connection.onreconnected(() => {
            if (!disposed) callbacks.current.onReconnect();
        });
        const start = async () => {
            if (disposed) return;
            try {
                await connection.start();
                if (!disposed) callbacks.current.onReconnect();
            } catch {
                if (!disposed) retry = setTimeout(start, 5000);
            }
        };
        connection.onclose(() => {
            if (!disposed) retry = setTimeout(start, 5000);
        });
        void start();
        return () => {
            disposed = true;
            clearTimeout(retry);
            void connection.stop();
        };
    }, [userId]);
};
