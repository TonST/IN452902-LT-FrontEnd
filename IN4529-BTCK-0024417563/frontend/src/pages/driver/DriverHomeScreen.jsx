import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, PAYMENT_METHOD_VI } from '../../api/client';
import { useApp } from '../../context/AppContext';
import { Icon } from '../../components/Icons';

const LOC_PRESETS = [
  { name: 'Chợ Cao Lãnh (P.2)', lat: 10.457, lng: 105.635 },
  { name: 'Đại học Đồng Tháp (P.6)', lat: 10.423, lng: 105.643 },
  { name: 'Quảng trường Văn Miếu (P.1)', lat: 10.456, lng: 105.631 }
];

/**
 * Màn hình chính Tài xế: Nút gạt xanh "Sẵn sàng nhận đơn" + Đơn gần đây (DRV-01, DRV-02, DRV-03, DRV-11)
 */
export default function DriverHomeScreen() {
  const { navigate, toast } = useApp();
  const [profile, setProfile] = useState(null);
  const [available, setAvailable] = useState([]);

  const load = useCallback(async () => {
    try {
      const [me, avail] = await Promise.all([api('/api/driver/me'), api('/api/driver/available-orders')]);
      setProfile(me);
      setAvailable(avail);
    } catch (e) { toast(e.message, 'error'); }
  }, [toast]);

  useEffect(() => { load(); }, [load]);
  useEffect(() => {
    const t = setInterval(load, 8000);
    return () => clearInterval(t);
  }, [load]);

  async function toggleOnline() {
    if (!profile) return;
    try {
      await api('/api/driver/me/availability', { method: 'PATCH', body: { isOnline: !profile.isOnline } });
      toast(!profile.isOnline ? 'Đã bật Sẵn sàng nhận đơn!' : 'Đã tắt nhận đơn.');
      load();
    } catch (e) { toast(e.message, 'error'); }
  }

  async function updateLoc(preset) {
    try {
      await api('/api/driver/me/location', { method: 'PATCH', body: { lat: preset.lat, lng: preset.lng } });
      toast(`Đã cập nhật GPS: ${preset.name}`);
      load();
    } catch (e) { toast(e.message, 'error'); }
  }

  async function acceptOrder(id) {
    try {
      await api(`/api/driver/orders/${id}/accept`, { method: 'POST' });
      toast('Nhận đơn thành công!');
      navigate('/driver/active');
    } catch (e) { toast(e.message, 'error'); }
  }

  const isOnline = !!profile?.isOnline;

  return (
    <div className="stack">
      {/* Big Emerald Toggle Card matching mockup */}
      <section className={`driver-toggle-banner ${isOnline ? '' : 'offline'}`}>
        <div className="row" style={{ gap: 14 }}>
          <div className={`drv-online-badge ${isOnline ? '' : 'offline'}`}>
            <Icon.CheckCircle size={26} />
          </div>
          <div>
            <div style={{ fontSize: 18, fontWeight: 800 }}>{isOnline ? 'Sẵn sàng nhận đơn' : 'Đang ngoại tuyến'}</div>
            <div style={{ fontSize: 13, opacity: 0.92 }}>
              {isOnline ? `${profile?.fullName} (${profile?.plateNumber}) • Bật để bắt đầu nhận đơn hàng` : 'Bật công tắc bên phải để hiển thị đơn mới gần vị trí bạn'}
            </div>
          </div>
        </div>
        <button
          type="button"
          className={`toggle-switch ${isOnline ? 'on' : ''}`}
          aria-label="Bật tắt sẵn sàng nhận đơn"
          onClick={toggleOnline}
        />
      </section>

      {profile?.activeOrder && (
        <div className="note-bar row-between">
          <span>Bạn đang giao đơn <strong className="mono">{profile.activeOrder.code}</strong> ({profile.activeOrder.restaurantName})</span>
          <button className="btn btn-primary btn-sm btn-pill" onClick={() => navigate('/driver/active')}>Mở lộ trình giao →</button>
        </div>
      )}

      {/* Đơn hàng gần đây (Available Nearby Orders) */}
      <section className="panel">
        <div className="panel-head">
          <h2>Đơn hàng gần đây ({available.length})</h2>
          <div className="row">
            <select onChange={e => { const p = LOC_PRESETS[Number(e.target.value)]; if (p) updateLoc(p); }} defaultValue="" style={{ padding: '6px 10px', borderRadius: 8, border: '1px solid var(--border)', font: 'inherit', fontSize: 13 }}>
              <option value="">Chọn vị trí GPS...</option>
              {LOC_PRESETS.map((p, i) => <option key={p.name} value={i}>{p.name}</option>)}
            </select>
            <button className="btn btn-sm" onClick={load}>Làm mới</button>
          </div>
        </div>

        {!isOnline ? (
          <div className="empty">Hãy gạt nút xanh phía trên để bắt đầu nhận đơn hàng quanh khu vực Cao Lãnh.</div>
        ) : available.length === 0 ? (
          <div className="empty">Hiện chưa có đơn nào đang ở trạng thái Chờ tài xế.</div>
        ) : (
          <div className="stack">
            {available.map(o => (
              <article key={o.id} className="order-card" style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap' }}>
                <div className="row" style={{ gap: 14, flex: 1 }}>
                  <div style={{ width: 54, height: 54, borderRadius: 12, background: 'var(--brand-soft)', color: 'var(--brand)', display: 'grid', placeItems: 'center', flexShrink: 0 }}>
                    <Icon.Scooter size={24} />
                  </div>
                  <div className="stack" style={{ gap: 4 }}>
                    <div className="row">
                      <strong className="mono" style={{ fontSize: 15 }}>#{o.code.slice(-4)}</strong>
                      <span className="badge badge-accent">Giao hàng • {PAYMENT_METHOD_VI[o.paymentMethod] || o.paymentMethod}</span>
                      <span className="badge badge-brand">Phí ship {formatMoney(o.shippingFee)}</span>
                    </div>
                    <div className="small"><span className="dot-pickup">●</span> <strong>{o.restaurantName}</strong> ({o.pickupDistanceKm} km từ bạn)</div>
                    <div className="small muted"><span className="dot-dropoff">●</span> {o.deliveryAddressText} ({o.deliveryDistanceKm} km)</div>
                  </div>
                </div>
                <div style={{ textAlign: 'right' }}>
                  <div className="small muted" style={{ marginBottom: 6 }}>Thu: <strong className="mono">{formatMoney(o.total)}</strong></div>
                  <button className="btn btn-primary btn-pill" disabled={!!profile?.activeOrder} onClick={() => acceptOrder(o.id)}>
                    {profile?.activeOrder ? 'Đang giữ 1 đơn' : 'Đi giao'}
                  </button>
                </div>
              </article>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
