import React, { useState, useEffect, useRef } from 'react';
import { LdapUser } from '../../types';
import { getUsers } from '../services/api';

interface AssigneePickerProps {
  selectedUid?: string;
  selectedName?: string;
  isOther?: boolean;
  otherName?: string;
  onChange: (data: { uid?: string; name?: string; isOther: boolean; otherName?: string }) => void;
}

const AssigneePicker: React.FC<AssigneePickerProps> = ({
  selectedUid, selectedName, isOther, otherName, onChange
}) => {
  const [users, setUsers] = useState<LdapUser[]>([]);
  const [search, setSearch] = useState('');
  const [open, setOpen] = useState(false);
  const [loading, setLoading] = useState(false);
  const [otherInput, setOtherInput] = useState(otherName || '');
  const dropdownRef = useRef<HTMLDivElement>(null);

  // Close dropdown on outside click
  useEffect(() => {
    const handler = (e: MouseEvent) => {
      if (dropdownRef.current && !dropdownRef.current.contains(e.target as Node))
        setOpen(false);
    };
    document.addEventListener('mousedown', handler);
    return () => document.removeEventListener('mousedown', handler);
  }, []);

  // Fetch users when search changes
  useEffect(() => {
    const timer = setTimeout(async () => {
      setLoading(true);
      try {
        const result = await getUsers(search || undefined);
        setUsers(result);
      } catch {
        setUsers([]);
      } finally {
        setLoading(false);
      }
    }, 300);
    return () => clearTimeout(timer);
  }, [search]);

  const displayValue = isOther
    ? (otherInput || 'Others')
    : (selectedName || 'Select assignee...');

  const handleSelect = (user: LdapUser) => {
    onChange({ uid: user.uid, name: user.displayName, isOther: false });
    setOpen(false);
    setSearch('');
  };

  const handleOthers = () => {
    onChange({ isOther: true, otherName: otherInput });
    setOpen(false);
  };

  const handleOtherNameChange = (val: string) => {
    setOtherInput(val);
    onChange({ isOther: true, otherName: val });
  };

  return (
    <div style={{ position: 'relative' }} ref={dropdownRef}>
      {/* Trigger */}
      <button
        type="button"
        className="input"
        style={{ textAlign: 'left', display: 'flex', alignItems: 'center', justifyContent: 'space-between', cursor: 'pointer' }}
        onClick={() => setOpen(o => !o)}
      >
        <span style={{ color: (selectedUid || isOther) ? 'var(--text)' : 'var(--text4)' }}>
          {displayValue}
        </span>
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="var(--text4)" strokeWidth="2" strokeLinecap="round">
          <polyline points="6 9 12 15 18 9"/>
        </svg>
      </button>

      {/* Dropdown */}
      {open && (
        <div style={{
          position: 'absolute', top: 'calc(100% + 4px)', left: 0, right: 0,
          background: 'white', border: '1.5px solid var(--border2)', borderRadius: 'var(--radius)',
          boxShadow: 'var(--shadow-md)', zIndex: 200, maxHeight: 300, overflow: 'hidden',
          display: 'flex', flexDirection: 'column'
        }}>
          {/* Search */}
          <div style={{ padding: '8px 10px', borderBottom: '1px solid var(--border)' }}>
            <input
              className="input"
              style={{ padding: '7px 10px', fontSize: 13 }}
              placeholder="Search users..."
              value={search}
              onChange={e => setSearch(e.target.value)}
              autoFocus
            />
          </div>

          {/* User list */}
          <div style={{ overflowY: 'auto', flex: 1 }}>
            {loading && (
              <div style={{ padding: '12px 14px', color: 'var(--text4)', fontSize: 13 }}>Loading...</div>
            )}
            {!loading && users.map(user => (
              <div
                key={user.uid}
                onClick={() => handleSelect(user)}
                style={{
                  padding: '10px 14px', cursor: 'pointer', display: 'flex', alignItems: 'center', gap: 10,
                  background: selectedUid === user.uid ? 'var(--primary-light)' : 'transparent'
                }}
                onMouseEnter={e => { if (selectedUid !== user.uid) (e.target as HTMLElement).closest('div')!.style.background = 'var(--surface2)'; }}
                onMouseLeave={e => { if (selectedUid !== user.uid) (e.target as HTMLElement).closest('div')!.style.background = 'transparent'; }}
              >
                <div style={{ width: 30, height: 30, borderRadius: '50%', background: 'var(--primary-light)', color: 'var(--primary)', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: 11, fontWeight: 600, flexShrink: 0 }}>
                  {user.displayName.split(' ').map(w => w[0]).slice(0, 2).join('').toUpperCase()}
                </div>
                <div>
                  <div style={{ fontSize: 13, fontWeight: 500, color: 'var(--text)' }}>{user.displayName}</div>
                  {user.department && <div style={{ fontSize: 11, color: 'var(--text4)' }}>{user.department}</div>}
                </div>
                {selectedUid === user.uid && (
                  <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="var(--primary)" strokeWidth="2.5" style={{ marginLeft: 'auto' }}>
                    <polyline points="20 6 9 17 4 12"/>
                  </svg>
                )}
              </div>
            ))}

            {/* Others option */}
            <div
              onClick={handleOthers}
              style={{
                padding: '10px 14px', cursor: 'pointer', display: 'flex', alignItems: 'center', gap: 10,
                borderTop: '1px solid var(--border)', background: isOther ? 'var(--primary-light)' : 'transparent'
              }}
            >
              <div style={{ width: 30, height: 30, borderRadius: '50%', background: 'var(--surface2)', color: 'var(--text3)', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                  <path d="M20 21v-2a4 4 0 00-4-4H8a4 4 0 00-4 4v2"/><circle cx="12" cy="7" r="4"/>
                </svg>
              </div>
              <div style={{ fontSize: 13, fontWeight: 500, color: 'var(--text)' }}>Others (not in directory)</div>
              {isOther && (
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="var(--primary)" strokeWidth="2.5" style={{ marginLeft: 'auto' }}>
                  <polyline points="20 6 9 17 4 12"/>
                </svg>
              )}
            </div>
          </div>
        </div>
      )}

      {/* Others text input */}
      {isOther && (
        <input
          className="input"
          style={{ marginTop: 8 }}
          placeholder="Enter the person's name"
          value={otherInput}
          onChange={e => handleOtherNameChange(e.target.value)}
        />
      )}
    </div>
  );
};

export default AssigneePicker;