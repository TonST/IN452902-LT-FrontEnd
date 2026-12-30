import React, { useEffect, useState, useCallback } from 'react';
import { api, formatTime } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Duyệt hồ sơ Quán ăn và Tài xế chờ duyệt (ADM-01)
 */
export default function ApprovalsScreen() {
  const { toast } = useApp();
  const [pending, setPending] = useState({ pendingRestaurants: [], pendingDrivers: [] });

  const load = useCallback(async () => {
    try { setPending(await api('/api/admin/pending-approvals')); }
    catch (e) { toast(e.message, 'error'); }
  }, [toast]);

  useEffect(() => { load(); }, [load]);

  async function decideRestaurant(id, approved) {
    try {
      await api(`/api/admin/restaurants/${id}/approval`, { method: 'PATCH', body: { approved } });
      toast(approved ? 'Đã phê duyệt quán ăn thành công!' : 'Đã từ chối hồ sơ quán.');
      load();
    } catch (e) { toast(e.message, 'error'); }
  }

  async function decideDriver(userId, approved) {
    try {
      await api(`/api/admin/drivers/${userId}/approval`, { method: 'PATCH', body: { approved } });
      toast(approved ? 'Đã phê duyệt tài xế thành công!' : 'Đã từ chối hồ sơ tài xế.');
      load();
    } catch (e) { toast(e.message, 'error'); }
  }

  return (
    <div className="grid-2">
      <section className="panel">
        <div className="panel-head">
          <h2>Quán ăn chờ duyệt ({pending.pendingRestaurants.length})</h2>
          <button className="btn btn-sm" onClick={load}>Làm mới</button>
        </div>
        {pending.pendingRestaurants.length === 0 ? <div className="empty">Không có quán ăn chờ duyệt.</div> : (
          <div className="stack">
            {pending.pendingRestaurants.map(r => (
              <div key={r.id} className="order-card">
                <strong>{r.name}</strong>
                <div className="small muted">{r.address} • SĐT: {r.phone} • Đăng ký: {formatTime(r.createdAt)}</div>
                <div className="row">
                  <button className="btn btn-primary btn-sm" onClick={() => decideRestaurant(r.id, true)}>Phê duyệt</button>
                  <button className="btn btn-danger btn-sm" onClick={() => decideRestaurant(r.id, false)}>Từ chối</button>
                </div>
              </div>
            ))}
          </div>
        )}
      </section>

      <section className="panel">
        <div className="panel-head"><h2>Tài xế chờ duyệt ({pending.pendingDrivers.length})</h2></div>
        {pending.pendingDrivers.length === 0 ? <div className="empty">Không có tài xế chờ duyệt.</div> : (
          <div className="stack">
            {pending.pendingDrivers.map(d => (
              <div key={d.userId} className="order-card">
                <strong>{d.fullName}</strong>
                <div className="small muted">{d.vehicleType} • Biển số {d.plateNumber} • SĐT: {d.phone}</div>
                <div className="row">
                  <button className="btn btn-primary btn-sm" onClick={() => decideDriver(d.userId, true)}>Phê duyệt</button>
                  <button className="btn btn-danger btn-sm" onClick={() => decideDriver(d.userId, false)}>Từ chối</button>
                </div>
              </div>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
