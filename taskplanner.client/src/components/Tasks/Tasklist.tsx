import React, { useEffect, useState, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { format } from 'date-fns';
import { Task, TaskFilter, TaskListResponse, TaskPriority, TaskStatus } from '../../types';
import { getTasks, getUsers } from '../../services/api';
import { LdapUser } from '../../types';

const priorityColors: Record<string, string> = {
  Low: 'var(--text3)', Medium: '#b54708', High: '#b42318', Critical: '#6941c6'
};

const TaskList: React.FC = () => {
  const navigate = useNavigate();
  const [data, setData] = useState<TaskListResponse | null>(null);
const [searchText, setSearchText] = useState('');
const [showList, setShowList] = useState(false);
const [users, setUsers] = useState<LdapUser[]>([]);
  const [loading, setLoading] = useState(true);
  const [filter, setFilter] = useState<TaskFilter>({ page: 1, pageSize: 20 });

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [taskData, userList] = await Promise.all([getTasks(filter), getUsers()]);
      setData(taskData);
      setUsers(userList);
    } finally {
      setLoading(false);
    }
  }, [filter]);

  useEffect(() => { load(); }, [load]);

  useEffect(() => {
  if (!searchText.trim()) {
    setUsers([]);
    setShowList(false);
    return;
  }

  const timer = setTimeout(() => {
    getUsers(searchText)
      .then((data) => {
        setUsers(data || []);
        setShowList(true);
      })
      .catch(() => {
        setUsers([]);
        setShowList(false);
      });
  }, 300);

  return () => clearTimeout(timer);
}, [searchText]);

  const setF = (patch: Partial<TaskFilter>) => setFilter(f => ({ ...f, ...patch, page: 1 }));

  const presetActive = (p: string) => filter.datePreset === p && !filter.deadlineFrom;

  return (
    <div>
      {/* KPI strip */}
      {data && (
        <div className="stat-grid" style={{ marginBottom: 24 }}>
          <StatPill label="Total Pending" value={data.pendingCount} color="var(--primary)" />
          <StatPill label="Overdue" value={data.overdueCount} color="var(--danger)" />
          <StatPill label="Due This Week" value={data.dueThisWeekCount} color="var(--warning)" />
          <StatPill label="Completed This Month" value={data.completedThisMonthCount} color="var(--success)" />
        </div>
      )}

      {/* Filters */}
      <div className="card" style={{ padding: 16, marginBottom: 20 }}>
        <div className="filter-bar">
          {/* Search */}
          <input className="input" placeholder="Search tasks..." value={filter.searchText || ''}
            onChange={e => setF({ searchText: e.target.value })}
            style={{ minWidth: 220 }} />

          {/* Assigned To */}
<div style={{ position: 'relative', minWidth: 240 }}>
  <input
    className="input"
    placeholder={
      filter.assigneeLdapUid
        ? "Selected Assignee"
        : "All Users / Search assignee..."
    }
    value={searchText}
    onChange={(e) => {
      const value = e.target.value;

      setSearchText(value);

      if (!value.trim()) {
        setF({ assigneeLdapUid: undefined });
        setUsers([]);
        setShowList(false);
        return;
      }

      // typing again = reopen search mode
      setF({ assigneeLdapUid: undefined });
      setShowList(true);
    }}
    onFocus={() => {
      // show only when no user selected
      if (!filter.assigneeLdapUid && users.length > 0) {
        setShowList(true);
      }
    }}
  />

  {/* SHOW ONLY when no user selected */}
  {showList && !filter.assigneeLdapUid && (
    <div
      className="card"
      style={{
        position: 'absolute',
        top: '105%',
        left: 0,
        right: 0,
        zIndex: 50,
        maxHeight: 240,
        overflowY: 'auto',
        padding: 8
      }}
    >
      {/* All Users */}
      <div
        onClick={() => {
          setF({ assigneeLdapUid: undefined });
          setSearchText('');
          setUsers([]);
          setShowList(false);
        }}
        style={{
          padding: '8px 10px',
          cursor: 'pointer',
          borderRadius: 6,
          fontWeight: 600,
          borderBottom: '1px solid var(--border)',
          marginBottom: 4
        }}
      >
        All Users
      </div>

      {users.length === 0 ? (
        <div style={{ padding: '8px 10px' }}>No users found</div>
      ) : (
        users.map((u) => (
          <div
            key={u.uid}
            onClick={() => {
              setF({ assigneeLdapUid: u.uid });
              setSearchText(u.displayName);

              // HIDE DROPDOWN AFTER SELECT
              setShowList(false);
              setUsers([]);
            }}
            style={{
              padding: '8px 10px',
              cursor: 'pointer',
              borderRadius: 6
            }}
          >
            {u.displayName}
          </div>
        ))
      )}
    </div>
  )}
</div>

          {/* Priority */}
          <select className="select" value={filter.priority || ''}
            onChange={e => setF({ priority: e.target.value as TaskPriority || undefined })}>
            <option value="">All Priorities</option>
            {['Low', 'Medium', 'High', 'Critical'].map(p => <option key={p} value={p}>{p}</option>)}
          </select>

          {/* Status */}
          <select className="select" value={filter.status || ''}
            onChange={e => setF({ status: e.target.value as TaskStatus || undefined })}>
            <option value="">All Statuses</option>
            {['Pending', 'InProgress', 'Delegated', 'Completed', 'Overdue', 'Cancelled'].map(s =>
              <option key={s} value={s}>{s}</option>)}
          </select>

          {/* Week presets */}
          <button className={`btn btn-sm ${presetActive('thisweek') ? 'btn-primary' : 'btn-outline'}`}
            onClick={() => setF({ datePreset: presetActive('thisweek') ? undefined : 'thisweek', deadlineFrom: undefined, deadlineTo: undefined })}>
            This Week
          </button>
          <button className={`btn btn-sm ${presetActive('nextweek') ? 'btn-primary' : 'btn-outline'}`}
            onClick={() => setF({ datePreset: presetActive('nextweek') ? undefined : 'nextweek', deadlineFrom: undefined, deadlineTo: undefined })}>
            Next Week
          </button>

          {/* Date range */}
          <input className="input" type="date" value={filter.deadlineFrom || ''}
            style={{ width: 160 }}
            onChange={e => setF({ deadlineFrom: e.target.value || undefined, datePreset: undefined })} />
          <span style={{ color: 'var(--text4)', fontSize: 13 }}>to</span>
          <input className="input" type="date" value={filter.deadlineTo || ''}
            style={{ width: 160 }}
            onChange={e => setF({ deadlineTo: e.target.value || undefined, datePreset: undefined })} />

          {/* Reset */}
          {(filter.searchText || filter.assigneeLdapUid || filter.priority || filter.status || filter.datePreset || filter.deadlineFrom) && (
            <button className="btn btn-ghost btn-sm"
              onClick={() => {
      // reset all filters
      setFilter({ page: 1, pageSize: 20 });

      // clear assignee textbox
      setSearchText('');

      // hide dropdown
      setShowList(false);

      // clear loaded users
      setUsers([]);
    }}>
              Clear filters
            </button>
          )}
        </div>
      </div>

      {/* Table */}
      <div className="card" style={{ overflow: 'hidden' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', padding: '16px 20px', borderBottom: '1px solid var(--border)' }}>
          <span style={{ fontSize: 14, fontWeight: 500, color: 'var(--text2)' }}>
            {loading ? 'Loading...' : `${data?.totalCount ?? 0} task${data?.totalCount !== 1 ? 's' : ''}`}
          </span>
          <button className="btn btn-primary btn-sm" onClick={() => navigate('/tasks/new')}>
            + New Task
          </button>
        </div>

        {!loading && (!data?.tasks.length) ? (
          <div className="empty-state">
            <svg width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5">
              <path d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2"/>
              <rect x="9" y="3" width="6" height="4" rx="2"/>
            </svg>
            <h3>No tasks found</h3>
            <p>Try adjusting your filters or create a new task.</p>
          </div>
        ) : (
          <div style={{ overflowX: 'auto' }}>
            <table className="table">
              <thead>
                <tr>
                  <th>Title</th>
                  <th>Priority</th>
                  <th>Assignee</th>
                  <th>Deadline</th>
                  <th>Status</th>
                  <th>Delegations</th>
                </tr>
              </thead>
              <tbody>
                {data?.tasks.map(task => (
                  <TaskRow key={task.taskId} task={task} onClick={() => navigate(`/tasks/${task.taskId}`)} />
                ))}
              </tbody>
            </table>
          </div>
        )}

        {/* Pagination */}
        {data && data.totalCount > (filter.pageSize ?? 20) && (
          <div style={{ padding: '14px 20px', borderTop: '1px solid var(--border)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <span style={{ fontSize: 13, color: 'var(--text3)' }}>
              Page {filter.page} of {Math.ceil(data.totalCount / (filter.pageSize ?? 20))}
            </span>
            <div style={{ display: 'flex', gap: 8 }}>
              <button className="btn btn-outline btn-sm" disabled={(filter.page ?? 1) <= 1}
                onClick={() => setFilter(f => ({ ...f, page: (f.page ?? 1) - 1 }))}>Previous</button>
              <button className="btn btn-outline btn-sm" disabled={(filter.page ?? 1) >= Math.ceil(data.totalCount / (filter.pageSize ?? 20))}
                onClick={() => setFilter(f => ({ ...f, page: (f.page ?? 1) + 1 }))}>Next</button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};

const TaskRow: React.FC<{ task: Task; onClick: () => void }> = ({ task, onClick }) => {
  const daysLeft = Math.ceil((new Date(task.deadline).getTime() - Date.now()) / 86400000);
  return (
    <tr onClick={onClick}>
      <td>
        <div style={{ fontWeight: 500, color: 'var(--text)', maxWidth: 320 }}>{task.title}</div>
        {task.description && (
          <div style={{ fontSize: 12, color: 'var(--text4)', marginTop: 2, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', maxWidth: 320 }}>
            {task.description}
          </div>
        )}
      </td>
      <td>
        <span className={`badge badge-${task.priority.toLowerCase()}`}
          style={{ color: priorityColors[task.priority] }}>
          {task.priorityLabel}
        </span>
      </td>
      <td>
        <div style={{ fontSize: 13, color: 'var(--text2)' }}>{task.displayAssigneeName}</div>
        {task.isOtherAssignee && <div style={{ fontSize: 11, color: 'var(--text4)' }}>External</div>}
      </td>
      <td>
        <div style={{ fontSize: 13, fontWeight: 500, color: task.isOverdue ? 'var(--danger)' : 'var(--text2)' }}>
          {format(new Date(task.deadline), 'dd MMM yyyy')}
        </div>
        <div style={{ fontSize: 11, color: task.isOverdue ? 'var(--danger)' : 'var(--text4)' }}>
          {task.isOverdue ? `${Math.abs(daysLeft)}d overdue` : daysLeft === 0 ? 'Today' : `${daysLeft}d left`}
        </div>
      </td>
      <td>
        <span className={`badge badge-${task.status.toLowerCase()}`}>{task.statusLabel}</span>
      </td>
      <td>
        {task.delegationChain.length > 0 ? (
          <span style={{ fontSize: 12, color: 'var(--primary)', fontWeight: 500 }}>
            {task.delegationChain.length} delegation{task.delegationChain.length > 1 ? 's' : ''}
          </span>
        ) : (
          <span style={{ fontSize: 12, color: 'var(--text4)' }}>—</span>
        )}
      </td>
    </tr>
  );
};

const StatPill: React.FC<{ label: string; value: number; color: string }> = ({ label, value, color }) => (
  <div className="card stat-card">
    <div className="stat-label">{label}</div>
    <div className="stat-value" style={{ color, fontSize: 28 }}>{value}</div>
  </div>
);

export default TaskList;