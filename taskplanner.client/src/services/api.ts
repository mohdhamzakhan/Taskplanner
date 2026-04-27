import axios from 'axios';
import {
  AuthUser, CreateTaskPayload, DashboardStats, DelegateTaskPayload,
  LdapUser, Task, TaskFilter, TaskListResponse
} from '../types';

const BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5022';

const api = axios.create({ baseURL: BASE_URL });

// Attach token to every request
api.interceptors.request.use(cfg => {
  const user = getStoredUser();
  if (user?.token) cfg.headers.Authorization = `Bearer ${user.token}`;
  return cfg;
});

// Auto-logout on 401
api.interceptors.response.use(
  res => res,
  err => {
    if (err.response?.status === 401) {
      localStorage.removeItem('auth_user');
      window.location.href = '/login';
    }
    return Promise.reject(err);
  }
);

// ── Auth ─────────────────────────────────────────────────────
export const login = async (username: string, password: string): Promise<AuthUser> => {
  const { data } = await api.post('/api/auth/login', { username, password });
  return {
    uid: data.uid,
    displayName: data.displayName,
    email: data.email,
    token: data.token,
    expiresAt: data.expiresAt
  };
};

export const getStoredUser = (): AuthUser | null => {
  try {
    const raw = localStorage.getItem('auth_user');
    if (!raw) return null;
    const user: AuthUser = JSON.parse(raw);
    if (new Date(user.expiresAt) < new Date()) {
      localStorage.removeItem('auth_user');
      return null;
    }
    return user;
  } catch { return null; }
};

export const storeUser = (user: AuthUser) =>
  localStorage.setItem('auth_user', JSON.stringify(user));

export const logout = () => {
  localStorage.removeItem('auth_user');
  window.location.href = '/login';
};

// ── Tasks ─────────────────────────────────────────────────────
export const getTasks = async (filter: TaskFilter = {}): Promise<TaskListResponse> => {
  const params = new URLSearchParams();
  if (filter.assigneeLdapUid) params.set('assigneeLdapUid', filter.assigneeLdapUid);
  if (filter.priority) params.set('priority', filter.priority);
  if (filter.status) params.set('status', filter.status);
  if (filter.deadlineFrom) params.set('deadlineFrom', filter.deadlineFrom);
  if (filter.deadlineTo) params.set('deadlineTo', filter.deadlineTo);
  if (filter.datePreset) params.set('datePreset', filter.datePreset);
  if (filter.searchText) params.set('searchText', filter.searchText);
  if (filter.page) params.set('page', String(filter.page));
  if (filter.pageSize) params.set('pageSize', String(filter.pageSize));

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

export const updateTask = async (id: string, payload: Partial<CreateTaskPayload & { status: string }>): Promise<Task> => {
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

export const getDashboardStats = async (assigneeLdapUid?: string): Promise<DashboardStats> => {
  const params = assigneeLdapUid ? `?assigneeLdapUid=${assigneeLdapUid}` : '';
  const { data } = await api.get(`/api/tasks/dashboard${params}`);
  return data;
};

// ── Users ─────────────────────────────────────────────────────
export const getUsers = async (search?: string): Promise<LdapUser[]> => {
  const params = search ? `?search=${encodeURIComponent(search)}` : '';
  const { data } = await api.get(`/api/users${params}`);
  return data;
};