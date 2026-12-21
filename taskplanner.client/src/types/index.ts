export type TaskPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type TaskStatus = 'Pending' | 'InProgress' | 'Delegated' | 'Completed' | 'Overdue' | 'Cancelled';
export type Department =
    | 'HR'
    | 'IT'
    | 'Sales'
    | 'Management'
    | 'Finance'
    | 'Operations'
    | 'Production-1'
    | 'Production-2'
    | 'Quality Assurance'
    | 'Technical Center'
    | 'PPC'
    | 'Procurement'
    | 'Maintance & Engineering';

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

export interface TaskComment {
    commentId: string;
    authorName: string;
    authorLdapUid: string;
    content: string;
    isStatusUpdate: boolean;
    previousStatus?: string;
    newStatus?: string;
    createdAt: string;
}

export interface TaskWatcher {
    ldapUid: string;
    displayName: string;
}

export interface Task {
    taskId: string;
    title: string;
    description?: string;
    // Three date fields
    startDate: string;
    followUpDate?: string;
    deadline: string;
    priority: TaskPriority;
    priorityLabel: string;
    status: TaskStatus;
    statusLabel: string;
    department?: string;
    category?: string;
    createdByName: string;
    createdByLdapUid: string;
    assigneeLdapUid?: string;
    assigneeName?: string;
    isOtherAssignee: boolean;
    assigneeOtherName?: string;
    displayAssigneeName: string;
    isAiGenerated: boolean;
    chromaDocumentId?: string;
    createdAt: string;
    updatedAt: string;
    isOverdue: boolean;
    isDueThisWeek: boolean;
    delegationChain: DelegationStep[];
    comments: TaskComment[];
    watchers: TaskWatcher[];
    parentTaskId?: string;
}

export interface TaskListResponse {
    tasks: Task[];
    totalCount: number;
    pendingCount: number;
    overdueCount: number;
    dueThisWeekCount: number;
    completedThisMonthCount: number;
    inProgressCount: number;
}

export interface CreateTaskPayload {
    title: string;
    description?: string;
    startDate: string;
    followUpDate?: string;
    deadline: string;
    priority: TaskPriority;
    department?: string;
    category?: string;
    assigneeLdapUid?: string;
    assigneeName?: string;
    isOtherAssignee: boolean;
    assigneeOtherName?: string;
    watcherUids: string[];
}

export interface UpdateTaskPayload {
    title?: string;
    description?: string;
    startDate?: string;
    followUpDate?: string;
    deadline?: string;
    priority?: TaskPriority;
    status?: TaskStatus;
    statusComment?: string;
    department?: string;
    category?: string;
    assigneeLdapUid?: string;
    assigneeName?: string;
    isOtherAssignee?: boolean;
    assigneeOtherName?: string;
}

export interface DelegateTaskPayload {
    toLdapUid?: string;
    toName?: string;
    isOtherAssignee: boolean;
    toOtherName?: string;
    notes?: string;
}

export interface AddCommentPayload {
    content: string;
    newStatus?: string;
}

export interface TaskFilter {
    assigneeLdapUid?: string;
    priority?: TaskPriority;
    status?: TaskStatus;
    department?: string;
    deadlineFrom?: string;
    deadlineTo?: string;
    datePreset?: 'thisweek' | 'nextweek';
    searchText?: string;
    page?: number;
    pageSize?: number;
    view?: "all" | "assigned" | "mine";
    isOverdue?: boolean;
    excludeOverdue?: boolean;
}

export interface DashboardStats {
    totalPending: number;
    totalOverdue: number;
    dueThisWeek: number;
    dueNextWeek: number;
    completedThisMonth: number;
    totalTasks: number;
    inProgress: number;
    byPriority: { priority: string; count: number }[];
    byStatus: { status: string; count: number }[];
    byDepartment: { department: string; count: number }[];
    weeklyCompletion: { week: string; completed: number; created: number }[];
    assigneeWorkload: { assigneeName: string; pendingTasks: number; overdueTasks: number }[];
    byCategory?: {
        name: string;
        count: number;
    }[];
}

export interface AiTaskSuggestion {
    title: string;
    description: string;
    suggestedPriority: string;
    suggestedDepartment?: string;
    sourceDocumentId: string;
    sourceText: string;
    alreadyExists: boolean;
}

export interface ChromaCollection {
    id: string;
    collectionId: string;
    collectionName: string;
    lastSyncedAt?: string;
}

export interface AuthUser {
    uid: string;
    displayName: string;
    email?: string;
    token: string;
    expiresAt: string;
}

export const DEPARTMENTS: Department[] = [
    "HR",
    "IT",
    "Sales",
    "Management",
    "Finance",
    "Operations",
    "Production-1",
    "Production-2",
    "Quality Assurance",
    "Technical Center",
    "PPC",
    "Procurement",
    "Maintance & Engineering"
];

