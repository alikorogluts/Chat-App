import { isAxiosError } from 'axios';
import type { NavigateFunction } from 'react-router-dom';
import api from '../../../../connection';
import { handleLogout } from '../../../../utils/handleLogout';
import type { log, Logs } from '../../type/LogsTypes';

export default async function getLogs(navigate: NavigateFunction): Promise<log[] | null> {
    const route = import.meta.env.VITE_ADMIN_LOGS_PATH || 'api/Admin/GetAllLogs';
    if (!/^[/]?[a-zA-Z0-9_-]+(?:[/][a-zA-Z0-9_-]+)*$/.test(route)) return null;
    try {
        const { data } = await api.get<Logs | log[]>(route);
        const rows = Array.isArray(data) ? data : data?.logs;
        if (!Array.isArray(rows) || !rows.every(row => row &&
            ['timestamp', 'type', 'user', 'action', 'details', 'ip'].every(
                key => typeof row[key as keyof log] === 'string'))) return null;
        return rows;
    } catch (error) {
        if (isAxiosError(error) && [401, 403].includes(error.response?.status ?? 0)) {
            handleLogout(undefined, undefined, navigate);
        }
        return null;
    }
}
