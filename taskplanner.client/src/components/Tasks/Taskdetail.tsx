import React, { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { format } from 'date-fns';
import { Task, DelegateTaskPayload } from '../../types';
import { getTask, updateTask, deleteTask, delegateTask } from '../../services/api';
import { useAuth } from '../../../hooks/useAuth';
import DelegationChainModal from '../DelegationChainModal';
import AssigneePicker from "../../Common/AssigneePicker";

const priorityColors: Record<string, string> = {
  Low: 'var(--text3)', Medium: '#b54708', High: '#b42318', Critical: '#6941c6'
};
const statusBadgeClass: Record<string, string> = {
  Pending: 'badge-pending', InProgress: 'badge-inprogress', Delegated: 'badge-delegated',
  Completed: 'badge-completed', Overdue: 'badge-overdue', Cancelled: 'badge-cancelled'
};

const TaskDetail: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { user } = useAuth();

  const [task, setTask] = useState<Task | null>(null);
  const [loading, setLoading] = useState(true);
  const [showChain, setShowChain] = useState(false);
  const [showDelegate, setShowDelegate] = useState(false);
  const [delegateForm, setDelegateForm] = useState<{ uid?: string; name?: string; isOther: boolean; otherName?: string; notes: string }>({ isOther: false, notes: '' });
  const [delegating, setDelegating] = useState(false);
  const [delegateError, setDelegateError] = useState('');
  const [statusUpdating, setStatusUpdating] = useState(false);

  useEffect(() => {
    if (!id) return;
    setLoading(true);
    getTask(id).then(setTask).catch(() => navigate('/tasks')).finally(() => setLoading(false));
  }, [id, navigate]);

  if (loading) return <div style={{ padding: 40, color: 'var(--text3)' }}>Loading task...</div>;
  if (!task) return null;

  const isCreator = user?.uid === task.createdByLdapUid;
  const isCurrentAssignee = user?.uid === task.assigneeLdapUid ||
    (task.delegationChain.length > 0 && task.delegationChain[task.delegationChain.length - 1].displayToName === user?.displayName);
  const canDelegate = isCurrentAssignee && task.status !== 'Completed' && task.status !== 'Cancelled';

  const handleStatusChange = async (status: string) => {
    setStatusUpdating(true);
    try {
      const updated = await updateTask(task.taskId, { status });
      setTask(updated);
    } finally {
      setStatusUpdating(false);
    }
  };

  const handleDelegate = async () => {
    if (!id) return;
    if (delegateForm.isOther && !delegateForm.otherName?.trim()) {
      setDelegateError('Please enter a name'); return;
    }
    if (!delegateForm.isOther && !delegateForm.uid) {
      setDelegateError('Please select an assignee'); return;
    }
    setDelegateError('');
    setDelegating(true);
    try {
      const payload: DelegateTaskPayload = {
        toLdapUid: delegateForm.isOther ? undefined : delegateForm.uid,
        toName: delegateForm.isOther ? undefined : delegateForm.name,
        isOtherAssignee: delegateForm.isOther,
        toOtherName: delegateForm.isOther ? delegateForm.otherName : undefined,
        notes: delegateForm.notes || undefined,
      };
      const updated = await delegateTask(id, payload);
      setTask(updated);
      setShowDelegate(false);
    } catch (e: any) {
      setDelegateError(e?.response?.data?.message || 'Delegation failed');
    } finally {
      setDelegating(false);
    }
  };

  const handleDelete = async () => {
    if (!window.confirm('Delete this task? This cannot be undone.')) return;
    await deleteTask(task.taskId);
    navigate('/tasks');
  };

  const daysUntilDeadline = Math.ceil(
    (new Date(task.deadline).getTime() - Date.now()) / (1000 * 60 * 60 * 24)
  );

  return (
    <div style={{ maxWidth: 800, margin: '0 auto' }}>
      {/* Header card */}
      <div className="card" style={{ padding: 28, marginBottom: 20 }}>
        {/* Top row */}
        <div style={{ display: 'flex', alignItems: 'flex-start', justifyContent: 'space-between', gap: 16, marginBottom: 20 }}>
          <div style={{ flex: 1 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginBottom: 10, flexWrap: 'wrap' }}>
              <span className={`badge badge-${task.status.toLowerCase()}`}>{task.statusLabel}</span>
              <span className={`badge badge-${task.priority.toLowerCase()}`}
                style={{ color: priorityColors[task.priority] }}>
                ● {task.priorityLabel}
              </span>
              {task.isOverdue && <span className="badge badge-overdue">⚠ Overdue</span>}
            </div>
            <h1 style={{ fontSize: 22, fontWeight: 600, color: 'var(--text)', lineHeight: 1.3 }}>{task.title}</h1>
          </div>
          <div style={{ display: 'flex', gap: 8, flexShrink: 0 }}>
            {isCreator && (
              <button className="btn btn-danger btn-sm" onClick={handleDelete}>Delete</button>
            )}
          </div>
        </div>

        {/* Description */}
        {task.description && (
          <p style={{ color: 'var(--text2)', fontSize: 14, lineHeight: 1.7, marginBottom: 20, padding: '14px', background: 'var(--surface2)', borderRadius: 'var(--radius)' }}>
            {task.description}
          </p>
        )}

        {/* Meta grid */}
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 16 }}>
          <MetaCard label="Deadline">
            <div style={{ fontWeight: 600, color: task.isOverdue ? 'var(--danger)' : 'var(--text)' }}>
              {format(new Date(task.deadline), 'dd MMM yyyy')}
            </div>
            <div style={{ fontSize: 12, color: task.isOverdue ? 'var(--danger)' : 'var(--text4)' }}>
              {task.isOverdue ? `${Math.abs(daysUntilDeadline)}d overdue` : daysUntilDeadline === 0 ? 'Due today' : `${daysUntilDeadline}d remaining`}
            </div>
          </MetaCard>

          <MetaCard label="Assignee">
            <button
              style={{ background: 'none', border: 'none', padding: 0, cursor: task.delegationChain.length > 0 ? 'pointer' : 'default', textAlign: 'left' }}
              onClick={() => task.delegationChain.length > 0 && setShowChain(true)}
            >
              <div style={{ fontWeight: 600, color: task.delegationChain.length > 0 ? 'var(--primary)' : 'var(--text)', textDecoration: task.delegationChain.length > 0 ? 'underline dotted' : 'none' }}>
                {/* Assignor always sees Person 1 (original assignee) */}
                {isCreator && task.delegationChain.length > 0
                  ? task.displayAssigneeName   // show original
                  : task.delegationChain.length > 0
                    ? task.delegationChain[task.delegationChain.length - 1].displayToName  // current effective
                    : task.displayAssigneeName}
              </div>
              {task.delegationChain.length > 0 && (
                <div style={{ fontSize: 12, color: 'var(--primary)' }}>
                  {task.delegationChain.length} delegation{task.delegationChain.length > 1 ? 's' : ''} · View chain →
                </div>
              )}
            </button>
          </MetaCard>

          <MetaCard label="Created By">
            <div style={{ fontWeight: 600, color: 'var(--text)' }}>{task.createdByName}</div>
            <div style={{ fontSize: 12, color: 'var(--text4)' }}>{format(new Date(task.createdAt), 'dd MMM yyyy')}</div>
          </MetaCard>
        </div>
      </div>

      {/* Actions card */}
      <div className="card" style={{ padding: 24, marginBottom: 20 }}>
        <h3 style={{ fontSize: 14, fontWeight: 600, color: 'var(--text2)', marginBottom: 16 }}>Actions</h3>
        <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
          {/* Status transitions */}
          {task.status === 'Pending' && (
            <button className="btn btn-primary btn-sm" disabled={statusUpdating}
              onClick={() => handleStatusChange('InProgress')}>
              Start Working
            </button>
          )}
          {(task.status === 'Pending' || task.status === 'InProgress' || task.status === 'Delegated') && (
            <button className="btn btn-sm" disabled={statusUpdating}
              style={{ background: 'var(--success-bg)', color: 'var(--success)', border: '1.5px solid #a9efc5' }}
              onClick={() => handleStatusChange('Completed')}>
              Mark Complete
            </button>
          )}
          {task.status !== 'Cancelled' && task.status !== 'Completed' && (
            <button className="btn btn-ghost btn-sm" disabled={statusUpdating}
              onClick={() => handleStatusChange('Cancelled')}>
              Cancel Task
            </button>
          )}
          {canDelegate && (
            <button className="btn btn-outline btn-sm" onClick={() => setShowDelegate(true)}>
              Delegate to Someone
            </button>
          )}
          {task.delegationChain.length > 0 && (
            <button className="btn btn-ghost btn-sm" onClick={() => setShowChain(true)}>
              View Delegation Chain ({task.delegationChain.length})
            </button>
          )}
        </div>
      </div>

      {/* Delegation form */}
      {showDelegate && (
        <div className="card" style={{ padding: 24 }}>
          <h3 style={{ fontSize: 14, fontWeight: 600, marginBottom: 16 }}>Delegate This Task</h3>
          <div style={{ marginBottom: 16 }}>
            <label className="label">Delegate To</label>
            <AssigneePicker
              selectedUid={delegateForm.uid}
              selectedName={delegateForm.name}
              isOther={delegateForm.isOther}
              otherName={delegateForm.otherName}
              onChange={data => setDelegateForm(f => ({ ...f, uid: data.uid, name: data.name, isOther: data.isOther, otherName: data.otherName }))}
            />
          </div>
          <div style={{ marginBottom: 16 }}>
            <label className="label">Notes (optional)</label>
            <textarea className="textarea" rows={3} placeholder="Any instructions for the new assignee..."
              value={delegateForm.notes}
              onChange={e => setDelegateForm(f => ({ ...f, notes: e.target.value }))} />
          </div>
          {delegateError && (
            <div style={{ background: 'var(--danger-bg)', color: 'var(--danger)', padding: '10px 14px', borderRadius: 'var(--radius)', fontSize: 13, marginBottom: 12 }}>
              {delegateError}
            </div>
          )}
          <div style={{ display: 'flex', gap: 10 }}>
            <button className="btn btn-primary btn-sm" onClick={handleDelegate} disabled={delegating}>
              {delegating ? 'Delegating...' : 'Confirm Delegation'}
            </button>
            <button className="btn btn-ghost btn-sm" onClick={() => setShowDelegate(false)}>Cancel</button>
          </div>
        </div>
      )}

      {/* Delegation chain modal */}
      {showChain && (
        <DelegationChainModal
          chain={task.delegationChain}
          originalAssigneeName={task.displayAssigneeName}
          onClose={() => setShowChain(false)}
        />
      )}
    </div>
  );
};

const MetaCard: React.FC<{ label: string; children: React.ReactNode }> = ({ label, children }) => (
  <div style={{ background: 'var(--surface2)', padding: 16, borderRadius: 'var(--radius)' }}>
    <div style={{ fontSize: 11, fontWeight: 500, color: 'var(--text4)', textTransform: 'uppercase', letterSpacing: '.5px', marginBottom: 6 }}>{label}</div>
    {children}
  </div>
);

export default TaskDetail;