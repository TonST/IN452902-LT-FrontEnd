import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, formatTime } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Thu nhập tài xế theo ngày/tuần/tháng (DRV-08)
 */
export default function EarningsScreen() {
  const { toast } = useApp();
  const [period, setPeriod] = useState('all');
  const [data, setData] = useState(null);

  const load = useCallback(async () => {
    try { setData(await api(`/api/driver/earnings?period=${period}`)); }
    catch (e) { toast(e.message, 'error'); }
  }, [period, toast]);

  useEffect(() => { load(); }, [load]);

  if (!data) return <div className="panel"><div className="empty">Đang tải báo cáo thu nhập...</div></div>;

  return (
    <div className="stack">
      <div className="row">
        {[['all', 'Tất cả'], ['day', 'Hôm nay'], ['week', '7 ngày'], ['month', '30 ngày']].map(([k, lbl]) => (
          <button key={k} className={`pill ${period === k ? 'active' : ''}`} onClick={() => setPeriod(k)}>{lbl}</button>
        ))}
      </div>

      <div className="grid-4">
        <div className="stat"><div className="stat-label">Chuyến hoàn thành</div><div className="stat-val">{data.completedTrips}</div></div>
        <div className="stat"><div className="stat-label">Thu nhập phí ship (DRV-08)</div><div className="stat-val" style={{ color: 'var(--brand)' }}>{formatMoney(data.totalEarnings)}</div></div>
        <div className="stat"><div className="stat-label">Tổng tiền COD đã thu</div><div className="stat-val" style={{ color: 'var(--accent)' }}>{formatMoney(data.totalCodCollected)}</div></div>
        <div className="stat"><div className="stat-label">Điểm đánh giá TB</div><div className="stat-val">★ {data.avgRating}</div></div>
      </div>

      <section className="panel">
        <div className="panel-head"><h3>Danh sách chuyến đã hoàn thành</h3></div>
        {data.trips.length === 0 ? <div className="empty">Chưa có chuyến hoàn thành trong kỳ này.</div> : (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã đơn</th><th>Quán</th><th>Quãng đường</th><th>Thanh toán</th><th>Phí ship</th><th>Hoàn tất</th></tr></thead>
              <tbody>
                {data.trips.map(t => (
                  <tr key={t.id}>
                    <td className="mono">{t.code}</td>
                    <td>{t.restaurantName}</td>
                    <td className="mono">{t.distanceKm} km</td>
                    <td>{t.paymentMethod}</td>
                    <td className="mono" style={{ color: 'var(--brand)' }}><strong>{formatMoney(t.shippingFee)}</strong></td>
                    <td className="small muted">{formatTime(t.deliveredAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
