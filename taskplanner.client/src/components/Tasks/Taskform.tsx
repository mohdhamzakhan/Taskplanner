import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { CreateTaskPayload, TaskPriority } from '../../types';
import { createTask } from '../../services/api';
import AssigneePicker from "../../Common/AssigneePicker";

const PRIORITIES: { value: TaskPriority; label: string; color: string }[] = [
  { value: 'Low', label: 'Low', color: 'var(--text3)' },
  { value: 'Medium', label: 'Medium', color: '#b54708' },
  { value: 'High', label: 'High', color: '#b42318' },
  { value: 'Critical', label: 'Critical', color: '#6941c6' },
];

const TaskForm: React.FC = () => {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const [form, setForm] = useState<{
    title: string;
    description: string;
    deadline: string;
    priority: TaskPriority;
    assigneeLdapUid?: string;
    assigneeName?: string;
    isOtherAssignee: boolean;
    assigneeOtherName?: string;
  }>({
    title: '',
    description: '',
    deadline: '',
    priority: 'Medium',
    isOtherAssignee: false,
  });

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!form.title.trim()) { setError('Title is required'); return; }
    if (!form.deadline) { setError('Deadline is required'); return; }
    if (form.isOtherAssignee && !form.assigneeOtherName?.trim()) {
      setError('Please enter the name for "Others"'); return;
    }

    setError('');
    setLoading(true);
    try {
      const payload: CreateTaskPayload = {
        title: form.title,
        description: form.description || undefined,
        deadline: new Date(form.deadline).toISOString(),
        priority: form.priority,
        assigneeLdapUid: form.isOtherAssignee ? undefined : form.assigneeLdapUid,
        assigneeName: form.isOtherAssignee ? undefined : form.assigneeName,
        isOtherAssignee: form.isOtherAssignee,
        assigneeOtherName: form.isOtherAssignee ? form.assigneeOtherName : undefined,
      };
      const task = await createTask(payload);
      navigate(`/tasks/${task.taskId}`);
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Failed to create task');
      console.log(err.response)
    } finally {
      setLoading(false);
    }
  };

  return (
    <div style={{ maxWidth: 680, margin: '0 auto' }}>
      <div className="card" style={{ padding: 32 }}>
        <h2 style={{ fontSize: 18, fontWeight: 600, marginBottom: 24 }}>Create New Task</h2>

        <form onSubmit={handleSubmit}>
          {/* Title */}
          <div style={{ marginBottom: 20 }}>
            <label className="label">Task Title <span style={{ color: 'var(--danger)' }}>*</span></label>
            <input
              className="input"
              placeholder="Enter a clear, descriptive task title"
              value={form.title}
              onChange={e => setForm(f => ({ ...f, title: e.target.value }))}
              required
            />
          </div>

          {/* Description */}
          <div style={{ marginBottom: 20 }}>
            <label className="label">Description</label>
            <textarea
              className="textarea"
              placeholder="Provide details, context, or acceptance criteria..."
              value={form.description}
              onChange={e => setForm(f => ({ ...f, description: e.target.value }))}
              rows={4}
            />
          </div>

          {/* Priority + Deadline row */}
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16, marginBottom: 20 }}>
            <div>
              <label className="label">Priority <span style={{ color: 'var(--danger)' }}>*</span></label>
              <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
                {PRIORITIES.map(p => (
                  <button
                    key={p.value}
                    type="button"
                    onClick={() => setForm(f => ({ ...f, priority: p.value }))}
                    style={{
                      padding: '7px 14px',
                      borderRadius: 20,
                      border: '1.5px solid',
                      borderColor: form.priority === p.value ? p.color : 'var(--border2)',
                      background: form.priority === p.value ? p.color + '15' : 'white',
                      color: form.priority === p.value ? p.color : 'var(--text3)',
                      fontSize: 13,
                      fontWeight: 500,
                      cursor: 'pointer',
                      transition: 'all .15s',
                      fontFamily: 'DM Sans, sans-serif',
                    }}
                  >
                    {p.label}
                  </button>
                ))}
              </div>
            </div>

            <div>
              <label className="label">Deadline <span style={{ color: 'var(--danger)' }}>*</span></label>
              <input
                className="input"
                type="datetime-local"
                value={form.deadline}
                onChange={e => setForm(f => ({ ...f, deadline: e.target.value }))}
                min={new Date().toISOString().slice(0, 16)}
                required
              />
            </div>
          </div>

          {/* Assignee */}
          <div style={{ marginBottom: 28 }}>
            <label className="label">Assign To</label>
            <AssigneePicker
              selectedUid={form.assigneeLdapUid}
              selectedName={form.assigneeName}
              isOther={form.isOtherAssignee}
              otherName={form.assigneeOtherName}
              onChange={data => setForm(f => ({
                ...f,
                assigneeLdapUid: data.uid,
                assigneeName: data.name,
                isOtherAssignee: data.isOther,
                assigneeOtherName: data.otherName,
              }))}
            />
          </div>

          {/* Error */}
          {error && (
            <div style={{ background: 'var(--danger-bg)', color: 'var(--danger)', padding: '10px 14px', borderRadius: 'var(--radius)', fontSize: 13, marginBottom: 16 }}>
              {error}
            </div>
          )}

          {/* Actions */}
          <div style={{ display: 'flex', gap: 10, justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => navigate('/tasks')}>
              Cancel
            </button>
            <button type="submit" className="btn btn-primary" disabled={loading}>
              {loading ? 'Creating...' : 'Create Task'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};

export default TaskForm;