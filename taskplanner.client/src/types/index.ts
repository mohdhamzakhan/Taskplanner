export type TaskPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type TaskStatus = 'Pending' | 'InProgress' | 'Delegated' | 'Completed' | 'Overdue' | 'Cancelled';

export interface LdapUser {
  uid: string;
  displayName: string;
  email?: string;
  department?: string;
  title?: string;
}

export interface DelegationStep {
  fromName: string;
  toName?: string;
  toOtherName?: string;
  isOtherAssignee: boolean;
  displayToName: string;
  chainLevel: number;
  delegatedAt: string;
  notes?: string;
}

export interface Task {
  taskId: string;
  title: string;
  description?: string;
  deadline: string;
  priority: TaskPriority;
  priorityLabel: string;
  status: TaskStatus;
  statusLabel: string;
  createdByName: string;
  createdByLdapUid: string;
  assigneeLdapUid?: string;
  assigneeName?: string;
  isOtherAssignee: boolean;
  assigneeOtherName?: string;
  displayAssigneeName: string;
  createdAt: string;
  updatedAt: string;
  isOverdue: boolean;
  isDueThisWeek: boolean;
  delegationChain: DelegationStep[];
}

export interface TaskListResponse {
  tasks: Task[];
  totalCount: number;
  pendingCount: number;
  overdueCount: number;
  dueThisWeekCount: number;
  completedThisMonthCount: number;
}

export interface CreateTaskPayload {
  title: string;
  description?: string;
  deadline: string;
  priority: TaskPriority;
  assigneeLdapUid?: string;
  assigneeName?: string;
  isOtherAssignee: boolean;
  assigneeOtherName?: string;
}

export interface DelegateTaskPayload {
  toLdapUid?: string;
  toName?: string;
  isOtherAssignee: boolean;
  toOtherName?: string;
  notes?: string;
}

export interface TaskFilter {
  assigneeLdapUid?: string;
  priority?: TaskPriority;
  status?: TaskStatus;
  deadlineFrom?: string;
  deadlineTo?: string;
  datePreset?: 'thisweek' | 'nextweek';
  searchText?: string;
  page?: number;
  pageSize?: number;
}

export interface DashboardStats {
  totalPending: number;
  totalOverdue: number;
  dueThisWeek: number;
  dueNextWeek: number;
  completedThisMonth: number;
  totalTasks: number;
  byPriority: { priority: string; count: number }[];
  byStatus: { status: string; count: number }[];
  weeklyCompletion: { week: string; completed: number; created: number }[];
  assigneeWorkload: { assigneeName: string; pendingTasks: number; overdueTasks: number }[];
}

export interface AuthUser {
  uid: string;
  displayName: string;
  email?: string;
  token: string;
  expiresAt: string;
}