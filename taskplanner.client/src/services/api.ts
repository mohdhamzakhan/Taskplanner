import axios from 'axios';
import {
    AuthUser, CreateTaskPayload, UpdateTaskPayload, DashboardStats,
    DelegateTaskPayload, AddCommentPayload, TaskComment,
    LdapUser, Task, TaskFilter, TaskListResponse,
    AiTaskSuggestion, ChromaCollection
} from '../types';

const BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5022';

export const api = axios.create({ baseURL: BASE_URL });

// ── Storage helpers ───────────────────────────────────────────
const STORAGE_KEY = 'tp_auth_user';

export const getStoredUser = (): AuthUser | null => {
    try {
        const raw = localStorage.getItem(STORAGE_KEY);
        if (!raw) return null;
        const user: AuthUser = JSON.parse(raw);
        if (new Date(user.expiresAt) < new Date()) {
            localStorage.removeItem(STORAGE_KEY);
            return null;
        }
        return user;
    } catch { return null; }
};

export const storeUser = (user: AuthUser): void =>
    localStorage.setItem(STORAGE_KEY, JSON.stringify(user));

export const clearUser = (): void =>
    localStorage.removeItem(STORAGE_KEY);

// ── Interceptors ──────────────────────────────────────────────
api.interceptors.request.use(cfg => {
    const user = getStoredUser();
    if (user?.token) cfg.headers.Authorization = `Bearer ${user.token}`;
    return cfg;
});

// On 401 — clear storage only; PrivateLayout handles redirect
api.interceptors.response.use(
    res => res,
    err => {
        if (err.response?.status === 401) clearUser();
        return Promise.reject(err);
    }
);

// ── Auth ──────────────────────────────────────────────────────
export const login = async (username: string, password: string): Promise<AuthUser> => {
    const { data } = await api.post('/api/auth/login', { username, password });
    console.log(data)
    return {
        uid: data.uid,
        displayName: data.displayName,
        email: data.email,
        token: data.token,
        expiresAt: data.expiresAt,
    };
};

// ── Tasks ─────────────────────────────────────────────────────
export const getTasks = async (filter: TaskFilter = {}): Promise<TaskListResponse> => {
    const params = new URLSearchParams();
    Object.entries(filter).forEach(([k, v]) => {
        if (v !== undefined && v !== '') params.set(k, String(v));
    });
    const { data } = await api.get(`/api/tasks?${params}`);
    return data;
};

export const getTask = async (id: string): Promise<Task> => {
    const { data } = await api.get(`/api/tasks/${id}`);
    return data;
};

export const createTask = async (payload: CreateTaskPayload): Promise<Task> => {
    const { data } = await api.post('/api/tasks', payload);
    return data;
};

export const updateTask = async (id: string, payload: UpdateTaskPayload): Promise<Task> => {
    const { data } = await api.put(`/api/tasks/${id}`, payload);
    return data;
};

export const deleteTask = async (id: string): Promise<void> => {
    await api.delete(`/api/tasks/${id}`);
};

export const delegateTask = async (id: string, payload: DelegateTaskPayload): Promise<Task> => {
    const { data } = await api.post(`/api/tasks/${id}/delegate`, payload);
    return data;
};

export const addComment = async (id: string, payload: AddCommentPayload): Promise<TaskComment> => {
    const { data } = await api.post(`/api/tasks/${id}/comments`, payload);
    return data;
};

export const getDashboardStats = async (
    assigneeLdapUid?: string,
    department?: string
): Promise<DashboardStats> => {
    const params = new URLSearchParams();
    if (assigneeLdapUid) params.set('assigneeLdapUid', assigneeLdapUid);
    if (department) params.set('department', department);
    const { data } = await api.get(`/api/tasks/dashboard?${params}`);
    return data;
};

// ── Users ─────────────────────────────────────────────────────
export const getUsers = async (search?: string): Promise<LdapUser[]> => {
    const params = search ? `?search=${encodeURIComponent(search)}` : '';
    const { data } = await api.get(`/api/users${params}`);
    return data;
};

// ── ChromaDB / AI ─────────────────────────────────────────────
export const getAiSuggestions = async (): Promise<AiTaskSuggestion[]> => {
    const { data } = await api.get('/api/chroma/suggestions');
    return data;
};

export const acceptAiSuggestion = async (payload: {
    title: string;
    description?: string;
    priority?: string;
    department?: string;
    sourceDocumentId?: string;
    deadline?: string;
    followUpDate?: string
    assigneeLdapUid?: string;
    assigneeName?: string;
    isOtherAssignee?: boolean;
}): Promise<Task> => {
    const { data } = await api.post('/api/chroma/suggestions/accept', payload);
    return data;
};

export const getMyChromaCollection = async (): Promise<ChromaCollection> => {
    const { data } = await api.get('/api/chroma/collection');
    return data;
};

export const registerChromaCollection = async (payload: {
    collectionId: string;
    collectionName: string;
    userEmailHash?: string;
}): Promise<void> => {
    await api.post('/api/chroma/register', payload);
};

export const scanLiveAiSuggestions = async (days?: number): Promise<void> => {
    await api.post('/api/chroma/scan-live', { days });
};

export const addWatcher = async (
    taskId: string,
    payload: any
) => {
    const { data } =
        await api.post(
            `/api/tasks/${taskId}/watchers`,
            payload
        );

    return data;
};

export const removeWatcher = async (
    taskId: string,
    uid: string
) => {
    await api.delete(
        `/api/tasks/${taskId}/watchers/${uid}`
    );
};

export const getWatchingTasks = async () => {
    const { data } =
        await api.get(
            "/api/tasks/watching"
        );

    return data;
};