import React from 'react';
import { DelegationStep } from '../../types';
import { format } from 'date-fns';

interface Props {
  chain: DelegationStep[];
  originalAssigneeName: string;
  onClose: () => void;
}

const DelegationChainModal: React.FC<Props> = ({ chain, originalAssigneeName, onClose }) => {
  const initials = (name: string) =>
    name.split(' ').map(w => w[0]).slice(0, 2).join('').toUpperCase();

  const colors = ['var(--primary)', '#7f56d9', '#f79009', '#12b76a', '#f04438'];

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal" onClick={e => e.stopPropagation()} style={{ maxWidth: 480 }}>
        <div className="modal-header">
          <div>
            <h2 style={{ fontSize: 16, fontWeight: 600 }}>Delegation Chain</h2>
            <p style={{ fontSize: 13, color: 'var(--text3)', marginTop: 2 }}>
              Full assignment history for this task
            </p>
          </div>
          <button className="btn btn-ghost btn-sm" onClick={onClose}
            style={{ padding: '4px 8px' }}>
            <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
              <line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/>
            </svg>
          </button>
        </div>

        <div className="modal-body">
          {/* Original assignment */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 0 }}>
            <ChainStep
              label="Originally assigned to"
              name={originalAssigneeName}
              color={colors[0]}
              initials={initials(originalAssigneeName)}
              isFirst
            />

            {/* Delegation steps */}
            {chain.map((step, i) => (
              <ChainStep
                key={i}
                label={`Delegated by ${step.fromName}`}
                name={step.displayToName}
                color={colors[(i + 1) % colors.length]}
                initials={initials(step.displayToName || '?')}
                date={step.delegatedAt}
                notes={step.notes}
                isOther={step.isOtherAssignee}
                isLast={i === chain.length - 1}
              />
            ))}
          </div>

          {chain.length === 0 && (
            <div style={{ textAlign: 'center', color: 'var(--text4)', padding: '20px 0', fontSize: 13 }}>
              No delegations yet — task is with original assignee
            </div>
          )}
        </div>

        <div className="modal-footer">
          <button className="btn btn-outline btn-sm" onClick={onClose}>Close</button>
        </div>
      </div>
    </div>
  );
};

const ChainStep: React.FC<{
  label: string; name: string; color: string; initials: string;
  date?: string; notes?: string; isOther?: boolean; isFirst?: boolean; isLast?: boolean;
}> = ({ label, name, color, initials, date, notes, isOther, isFirst, isLast }) => (
  <div style={{ display: 'flex', gap: 16 }}>
    {/* Timeline line */}
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', flexShrink: 0 }}>
      <div style={{ width: 36, height: 36, borderRadius: '50%', background: color + '20', color, display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: 12, fontWeight: 600, border: `2px solid ${color}` }}>
        {isFirst ? (
          <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5">
            <path d="M20 21v-2a4 4 0 00-4-4H8a4 4 0 00-4 4v2"/><circle cx="12" cy="7" r="4"/>
          </svg>
        ) : initials}
      </div>
      {!isLast && <div style={{ width: 2, flex: 1, minHeight: 24, background: 'var(--border2)', margin: '4px 0' }} />}
    </div>

    {/* Content */}
    <div style={{ flex: 1, paddingBottom: isLast ? 0 : 20 }}>
      <div style={{ fontSize: 11, color: 'var(--text4)', fontWeight: 500, textTransform: 'uppercase', letterSpacing: '.4px' }}>
        {label}
      </div>
      <div style={{ fontSize: 15, fontWeight: 600, color: 'var(--text)', marginTop: 2 }}>
        {name}
        {isOther && (
          <span style={{ fontSize: 11, background: 'var(--surface2)', color: 'var(--text3)', padding: '2px 8px', borderRadius: 10, marginLeft: 8 }}>External</span>
        )}
      </div>
      {date && (
        <div style={{ fontSize: 12, color: 'var(--text4)', marginTop: 2 }}>
          {format(new Date(date), 'dd MMM yyyy, HH:mm')}
        </div>
      )}
      {notes && (
        <div style={{ fontSize: 13, color: 'var(--text3)', marginTop: 6, background: 'var(--surface2)', padding: '8px 12px', borderRadius: 6, fontStyle: 'italic' }}>
          "{notes}"
        </div>
      )}
    </div>
  </div>
);

export default DelegationChainModal;