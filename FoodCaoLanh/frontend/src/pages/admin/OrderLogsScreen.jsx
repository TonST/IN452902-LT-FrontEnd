import React, { useEffect, useState, useCallback } from 'react';
import { api, formatTime, ORDER_STATUS_VI, ROLE_VI } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Nhật ký trạng thái đơn hàng phục vụ tra cứu khiếu nại (ADM-06)
 */
export default function OrderLogsScreen() {
  const { toast } = useApp();
  const [filter, setFilter] = useState('');
  const [logs, setLogs] = useState([]);

  const load = useCallback(async () => {
    try { setLogs(await api(`/api/admin/order-logs?orderCode=${encodeURIComponent(filter)}`)); }
    catch (e) { toast(e.message, 'error'); }
  }, [filter, toast]);

  useEffect(() => { load(); }, [load]);

  return (
    <section className="panel">
      <div className="panel-head">
        <h2>Nhật ký trạng thái đơn hàng ({logs.length})</h2>
        <div className="row">
          <input value={filter} onChange={e => setFilter(e.target.value)} placeholder="Lọc mã đơn (VD: FCL-)..." style={{ padding: '7px 11px', border: '1px solid var(--border)', borderRadius: 8, font: 'inherit', minWidth: 220 }} />
          <button className="btn btn-sm" onClick={load}>Làm mới</button>
        </div>
      </div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã đơn</th><th>Chuyển trạng thái</th><th>Vai trò thực hiện</th><th>Lý do / Ghi chú</th><th>Thời gian</th></tr></thead>
          <tbody>
            {logs.map(l => (
              <tr key={l.id}>
                <td className="mono"><strong>{l.orderCode}</strong></td>
                <td className="small">{ORDER_STATUS_VI[l.fromStatus] || l.fromStatus} → <strong>{ORDER_STATUS_VI[l.toStatus] || l.toStatus}</strong></td>
                <td><span className="badge badge-neutral">{ROLE_VI[l.actorRole] || l.actorRole}</span></td>
                <td>{l.reason || '—'}</td>
                <td className="small muted">{formatTime(l.createdAt)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  );
}
