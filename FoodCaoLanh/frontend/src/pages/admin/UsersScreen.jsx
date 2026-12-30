import React, { useEffect, useState, useCallback } from 'react';
import { api, formatTime } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Quản lý người dùng có lọc vai trò/trạng thái và phân trang SQL (không lộ PasswordHash).
 */
export default function UsersScreen() {
  const { toast } = useApp();
  const [role, setRole] = useState('');
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [paged, setPaged] = useState({ items: [], totalCount: 0, totalPages: 1, page: 1 });

  const load = useCallback(async () => {
    try {
      const qs = new URLSearchParams({ page: String(page), pageSize: '8' });
      if (role) qs.set('role', role);
      if (status) qs.set('status', status);
      if (search.trim()) qs.set('search', search.trim());
      setPaged(await api(`/api/admin/users/paged?${qs}`));
    } catch (e) { toast(e.message, 'error'); }
  }, [role, status, search, page, toast]);

  useEffect(() => { load(); }, [load]);

  async function toggleLock(u) {
    const next = u.status === 'Locked' ? 'Active' : 'Locked';
    try {
      await api(`/api/admin/users/${u.id}/status`, { method: 'PATCH', body: { status: next } });
      toast(`Tài khoản ${u.phone} đã chuyển sang ${next}`);
      load();
    } catch (e) { toast(e.message, 'error'); }
  }

  return (
    <section className="panel stack">
      <div className="panel-head">
        <div>
          <h2>Quản lý người dùng ({paged.totalCount})</h2>
          <div className="small muted">Lọc theo vai trò, trạng thái và phân trang từ cơ sở dữ liệu</div>
        </div>
        <button className="btn btn-sm" onClick={load}>Làm mới</button>
      </div>

      <div className="row">
        <input
          style={{ padding: '7px 11px', border: '1px solid var(--border)', borderRadius: 10, minWidth: 200, font: 'inherit' }}
          placeholder="Tìm SĐT hoặc họ tên..."
          value={search}
          onChange={e => { setSearch(e.target.value); setPage(1); }}
        />
        <select value={role} onChange={e => { setRole(e.target.value); setPage(1); }} style={{ padding: '7px 10px', borderRadius: 10, border: '1px solid var(--border)', font: 'inherit' }}>
          <option value="">Tất cả vai trò</option>
          <option value="Customer">Customer</option>
          <option value="Restaurant">Restaurant</option>
          <option value="Driver">Driver</option>
          <option value="Admin">Admin</option>
        </select>
        <select value={status} onChange={e => { setStatus(e.target.value); setPage(1); }} style={{ padding: '7px 10px', borderRadius: 10, border: '1px solid var(--border)', font: 'inherit' }}>
          <option value="">Tất cả trạng thái</option>
          <option value="Active">Active</option>
          <option value="Pending">Pending</option>
          <option value="Locked">Locked</option>
          <option value="Rejected">Rejected</option>
        </select>
      </div>

      <div className="table-wrap">
        <table>
          <thead><tr><th>SĐT</th><th>Họ tên / Quán</th><th>Vai trò</th><th>Trạng thái</th><th>Ngày tạo</th><th>Thao tác</th></tr></thead>
          <tbody>
            {(paged.items || []).map(u => (
              <tr key={u.id}>
                <td className="mono">{u.phone}</td>
                <td><strong>{u.name}</strong></td>
                <td><span className="badge badge-neutral">{u.role}</span></td>
                <td><span className={`badge ${u.status === 'Active' ? 'badge-brand' : u.status === 'Pending' ? 'badge-warn' : 'badge-danger'}`}>{u.status}</span></td>
                <td className="small muted">{formatTime(u.createdAt)}</td>
                <td>
                  {u.role !== 'Admin' && (
                    <button className={`btn btn-sm ${u.status === 'Locked' ? 'btn-primary' : 'btn-danger'}`} onClick={() => toggleLock(u)}>
                      {u.status === 'Locked' ? 'Mở khóa' : 'Khóa'}
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {paged.totalPages > 1 && (
        <div className="row-between">
          <span className="small muted">Trang {paged.page} / {paged.totalPages}</span>
          <div className="row">
            <button className="btn btn-sm" disabled={page <= 1} onClick={() => setPage(p => Math.max(1, p - 1))}>← Trước</button>
            <button className="btn btn-sm" disabled={page >= paged.totalPages} onClick={() => setPage(p => p + 1)}>Sau →</button>
          </div>
        </div>
      )}
    </section>
  );
}
