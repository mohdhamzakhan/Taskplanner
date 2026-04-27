import React, { useEffect,useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer,
  PieChart, Pie, Cell, LineChart, Line, Legend, AreaChart, Area
} from 'recharts';
import { DashboardStats, LdapUser } from '../../types';
import { getDashboardStats, getUsers } from '../../services/api';

const PRIORITY_COLORS: Record<string, string> = {
  Low: '#94a3b8', Medium: '#f59e0b', High: '#ef4444', Critical: '#8b5cf6'
};
const STATUS_COLORS: Record<string, string> = {
  Pending: '#94a3b8', InProgress: '#3b82f6', Delegated: '#f97316',
  Completed: '#22c55e', Overdue: '#ef4444', Cancelled: '#e2e8f0'
};

const Dashboard: React.FC = () => {
  const navigate = useNavigate();
  const wrapperRef = useRef<HTMLDivElement>(null);
  const [stats, setStats] = useState<DashboardStats | null>(null);
  const [users, setUsers] = useState<LdapUser[]>([]);
  const [filterUid, setFilterUid] = useState('');
  const [loading, setLoading] = useState(true);
  const [searchText, setSearchText] = useState('');
  const [showList, setShowList] = useState(false);
  const [isSelected, setIsSelected] = useState(false);

  useEffect(() => {
    getUsers().then(setUsers).catch(() => {});
  }, []);

  useEffect(() => {
    setLoading(true);
    getDashboardStats(filterUid || undefined)
      .then(setStats)
      .finally(() => setLoading(false));
  }, [filterUid]);

  useEffect(() => {
  if (isSelected) return;

  if (!searchText.trim()) {
    setUsers([]);
    setShowList(false);
    return;
  }

  const timer = setTimeout(() => {
    getUsers(searchText)
      .then((data) => {
        setUsers(data);
        setShowList(true);
      })
      .catch(() => {
        setUsers([]);
        setShowList(false);
      });
  }, 300);

  return () => clearTimeout(timer);
}, [searchText, isSelected]);

useEffect(() => {
    const handleClick = (e: MouseEvent) => {
      if (!wrapperRef.current?.contains(e.target as Node)) {
        setShowList(false);
      }
    };

   document.addEventListener('click', handleClick);
return () => document.removeEventListener('click', handleClick);
  }, []);

  const clearFilter = () => {
  setFilterUid('');
  setSearchText('');
  setUsers([]);
  setShowList(false);
  setIsSelected(false);
};

  const filteredUsers = users.filter(u =>
  u.displayName.toLowerCase().includes(searchText.toLowerCase())
);
  return (
    <div>
      {/* Header + filter */}
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <div className="page-title">Dashboard</div>
          <div className="page-subtitle">Overview of all tasks and workloads</div>
        </div>
        <div style={{ display: 'flex', gap: 10 }}>
          <div style={{ position: 'relative', minWidth: 260 }}>
<input
              className="input"
              placeholder="Search assignee..."
              value={searchText}
              onChange={(e) => {
  setSearchText(e.target.value);
  setFilterUid('');
  setIsSelected(false);
}}
              onFocus={() => {
                if (users.length > 0) setShowList(true);
              }}
            />

            {showList && (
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
                {users.length === 0 ? (
                  <div style={{ padding: '8px 10px' }}>
                    No users found
                  </div>
                ) : (
                  users.slice(0, 20).map(u => (
                    <div
                      key={u.uid}
                      onMouseDown={() => {
  setFilterUid(u.uid);
  setSearchText(u.displayName);
  setShowList(false);
  setUsers([]);
  setIsSelected(true);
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

          {filterUid && (
            <button
              className="btn btn-sm"
              onClick={clearFilter}
            >
              Clear
            </button>
          )}
          <button className="btn btn-primary btn-sm" onClick={() => navigate('/tasks/new')}>
            + New Task
          </button>
        </div>
      </div>

      {loading || !stats ? (
        <div style={{ color: 'var(--text3)', padding: 40 }}>Loading dashboard...</div>
      ) : (
        <>
          {/* KPI cards */}
          <div className="stat-grid" style={{ marginBottom: 24 }}>
            <KpiCard label="Total Pending" value={stats.totalPending} sub="active tasks" color="var(--primary)" icon="⏳" />
            <KpiCard label="Overdue" value={stats.totalOverdue} sub="need attention" color="var(--danger)" icon="⚠️" />
            <KpiCard label="Due This Week" value={stats.dueThisWeek} sub="upcoming" color="var(--warning)" icon="📅" />
            <KpiCard label="Completed" value={stats.completedThisMonth} sub="this month" color="var(--success)" icon="✅" />
          </div>

          {/* Charts row 1 */}
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 20, marginBottom: 20 }}>
            {/* Tasks by Priority bar chart */}
            <div className="card" style={{ padding: 24 }}>
              <h3 style={{ fontSize: 14, fontWeight: 600, color: 'var(--text2)', marginBottom: 20 }}>Tasks by Priority</h3>
              <ResponsiveContainer width="100%" height={220}>
                <BarChart data={stats.byPriority} barCategoryGap="35%">
                  <CartesianGrid strokeDasharray="3 3" stroke="var(--border)" />
                  <XAxis dataKey="priority" tick={{ fontSize: 12, fill: 'var(--text3)' }} axisLine={false} tickLine={false} />
                  <YAxis tick={{ fontSize: 12, fill: 'var(--text3)' }} axisLine={false} tickLine={false} />
                  <Tooltip contentStyle={{ border: '1px solid var(--border)', borderRadius: 8, fontSize: 13 }} />
                  <Bar dataKey="count" radius={[4, 4, 0, 0]}>
                    {stats.byPriority.map((entry, i) => (
                      <Cell key={i} fill={PRIORITY_COLORS[entry.priority] || '#94a3b8'} />
                    ))}
                  </Bar>
                </BarChart>
              </ResponsiveContainer>
            </div>

            {/* Status donut */}
            <div className="card" style={{ padding: 24 }}>
              <h3 style={{ fontSize: 14, fontWeight: 600, color: 'var(--text2)', marginBottom: 20 }}>Status Breakdown</h3>
              <div style={{ display: 'flex', alignItems: 'center', gap: 24 }}>
                <ResponsiveContainer width="50%" height={180}>
                  <PieChart>
                    <Pie data={stats.byStatus} dataKey="count" nameKey="status"
                      cx="50%" cy="50%" innerRadius={45} outerRadius={75} paddingAngle={3}>
                      {stats.byStatus.map((entry, i) => (
                        <Cell key={i} fill={STATUS_COLORS[entry.status] || '#94a3b8'} />
                      ))}
                    </Pie>
                    <Tooltip contentStyle={{ border: '1px solid var(--border)', borderRadius: 8, fontSize: 13 }} />
                  </PieChart>
                </ResponsiveContainer>
                <div style={{ flex: 1 }}>
                  {stats.byStatus.map((s, i) => (
                    <div key={i} style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 8 }}>
                      <div style={{ width: 10, height: 10, borderRadius: '50%', background: STATUS_COLORS[s.status] || '#94a3b8', flexShrink: 0 }} />
                      <span style={{ fontSize: 12, color: 'var(--text3)', flex: 1 }}>{s.status}</span>
                      <span style={{ fontSize: 12, fontWeight: 600, color: 'var(--text)', fontFamily: 'DM Mono, monospace' }}>{s.count}</span>
                    </div>
                  ))}
                </div>
              </div>
            </div>
          </div>

          {/* Charts row 2 */}
          <div style={{ display: 'grid', gridTemplateColumns: '2fr 1fr', gap: 20, marginBottom: 20 }}>
            {/* Weekly trend area chart */}
            <div className="card" style={{ padding: 24 }}>
              <h3 style={{ fontSize: 14, fontWeight: 600, color: 'var(--text2)', marginBottom: 20 }}>Weekly Task Trend (8 weeks)</h3>
              <ResponsiveContainer width="100%" height={220}>
                <AreaChart data={stats.weeklyCompletion}>
                  <defs>
                    <linearGradient id="colorCreated" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="5%" stopColor="#3b82f6" stopOpacity={0.15}/>
                      <stop offset="95%" stopColor="#3b82f6" stopOpacity={0}/>
                    </linearGradient>
                    <linearGradient id="colorCompleted" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="5%" stopColor="#22c55e" stopOpacity={0.15}/>
                      <stop offset="95%" stopColor="#22c55e" stopOpacity={0}/>
                    </linearGradient>
                  </defs>
                  <CartesianGrid strokeDasharray="3 3" stroke="var(--border)" />
                  <XAxis dataKey="week" tick={{ fontSize: 11, fill: 'var(--text4)' }} axisLine={false} tickLine={false} />
                  <YAxis tick={{ fontSize: 11, fill: 'var(--text4)' }} axisLine={false} tickLine={false} />
                  <Tooltip contentStyle={{ border: '1px solid var(--border)', borderRadius: 8, fontSize: 12 }} />
                  <Legend wrapperStyle={{ fontSize: 12 }} />
                  <Area type="monotone" dataKey="created" stroke="#3b82f6" fill="url(#colorCreated)" strokeWidth={2} name="Created" />
                  <Area type="monotone" dataKey="completed" stroke="#22c55e" fill="url(#colorCompleted)" strokeWidth={2} name="Completed" />
                </AreaChart>
              </ResponsiveContainer>
            </div>

            {/* Assignee workload */}
            <div className="card" style={{ padding: 24 }}>
              <h3 style={{ fontSize: 14, fontWeight: 600, color: 'var(--text2)', marginBottom: 20 }}>Top Assignee Workload</h3>
              {stats.assigneeWorkload.length === 0 ? (
                <div style={{ color: 'var(--text4)', fontSize: 13, padding: '20px 0' }}>No data available</div>
              ) : (
                <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
                  {stats.assigneeWorkload.slice(0, 6).map((a, i) => (
                    <div key={i}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 4 }}>
                        <span style={{ fontSize: 12, color: 'var(--text2)', fontWeight: 500, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', maxWidth: '65%' }}>
                          {a.assigneeName}
                        </span>
                        <span style={{ fontSize: 12, color: 'var(--text4)' }}>
                          {a.pendingTasks} pending {a.overdueTasks > 0 && <span style={{ color: 'var(--danger)' }}>· {a.overdueTasks} overdue</span>}
                        </span>
                      </div>
                      <div style={{ height: 6, background: 'var(--surface2)', borderRadius: 3, overflow: 'hidden' }}>
                        <div style={{
                          height: '100%', borderRadius: 3,
                          width: `${Math.min(100, (a.pendingTasks / (stats.assigneeWorkload[0]?.pendingTasks || 1)) * 100)}%`,
                          background: a.overdueTasks > 0 ? 'var(--danger)' : 'var(--primary)',
                          transition: 'width .4s ease'
                        }} />
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>

          {/* Next week preview */}
          <div className="card" style={{ padding: 20 }}>
            <div style={{ display: 'flex', gap: 32 }}>
              <div>
                <div style={{ fontSize: 12, color: 'var(--text4)', fontWeight: 500, textTransform: 'uppercase', letterSpacing: '.5px' }}>Due Next Week</div>
                <div style={{ fontSize: 28, fontWeight: 600, color: 'var(--text)', fontFamily: 'DM Mono, monospace', marginTop: 4 }}>{stats.dueNextWeek}</div>
              </div>
              <div style={{ borderLeft: '1px solid var(--border)', paddingLeft: 32 }}>
                <div style={{ fontSize: 12, color: 'var(--text4)', fontWeight: 500, textTransform: 'uppercase', letterSpacing: '.5px' }}>Total Tasks</div>
                <div style={{ fontSize: 28, fontWeight: 600, color: 'var(--text)', fontFamily: 'DM Mono, monospace', marginTop: 4 }}>{stats.totalTasks}</div>
              </div>
            </div>
          </div>
        </>
      )}
    </div>
  );
};

const KpiCard: React.FC<{ label: string; value: number; sub: string; color: string; icon: string }> = ({ label, value, sub, color, icon }) => (
  <div className="card stat-card" style={{ position: 'relative', overflow: 'hidden' }}>
    <div style={{ position: 'absolute', right: 16, top: 16, fontSize: 28, opacity: .15 }}>{icon}</div>
    <div className="stat-label">{label}</div>
    <div className="stat-value" style={{ color }}>{value}</div>
    <div className="stat-sub">{sub}</div>
  </div>
);

export default Dashboard;