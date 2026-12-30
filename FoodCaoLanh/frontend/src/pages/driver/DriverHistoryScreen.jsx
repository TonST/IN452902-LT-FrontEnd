import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, formatTime } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Lịch sử chuyến & Đánh giá nhận được từ khách hàng (DRV-09, DRV-10)
 */
export default function DriverHistoryScreen() {
  const { toast } = useApp();
  const [data, setData] = useState(null);

  const load = useCallback(async () => {
    try { setData(await api('/api/driver/earnings?period=all')); }
    catch (e) { toast(e.message, 'error'); }
  }, [toast]);

  useEffect(() => { load(); }, [load]);

  if (!data) return <div className="panel"><div className="empty">Đang tải lịch sử...</div></div>;

  return (
    <div className="grid-2">
      <section className="panel">
        <div className="panel-head"><h2>Lịch sử chuyến đã giao ({data.trips.length})</h2></div>
        {data.trips.length === 0 ? <div className="empty">Chưa có chuyến nào.</div> : (
          <div className="stack">
            {data.trips.map(t => (
              <div key={t.id} className="order-card">
                <div className="row-between">
                  <strong className="mono">{t.code}</strong>
                  <strong className="mono price">{formatMoney(t.shippingFee)}</strong>
                </div>
                <div className="small">{t.restaurantName} → {t.deliveryAddressText}</div>
                <div className="small muted">{formatTime(t.deliveredAt)}</div>
              </div>
            ))}
          </div>
        )}
      </section>

      <section className="panel">
        <div className="panel-head">
          <h2>Đánh giá từ khách hàng (★ {data.avgRating})</h2>
        </div>
        {data.reviews.length === 0 ? <div className="empty">Chưa nhận được đánh giá nào.</div> : (
          <div className="stack">
            {data.reviews.map(rv => (
              <div key={rv.id} style={{ padding: '10px 0', borderBottom: '1px solid var(--border)' }}>
                <div className="row-between">
                  <span className="text-star">{'★'.repeat(rv.driverRating)}{'☆'.repeat(5 - rv.driverRating)}</span>
                  <span className="small muted">{formatTime(rv.createdAt)}</span>
                </div>
                <p style={{ margin: '4px 0 0' }}>{rv.comment}</p>
              </div>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
