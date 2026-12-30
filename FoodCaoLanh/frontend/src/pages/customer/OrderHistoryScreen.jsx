import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, formatTime, ORDER_STATUS_VI } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Lịch sử đơn hàng của khách (CUS-13)
 */
export default function OrderHistoryScreen() {
  const { navigate, toast } = useApp();
  const [orders, setOrders] = useState([]);

  const load = useCallback(async () => {
    try { setOrders(await api('/api/orders/mine')); }
    catch (e) { toast(e.message, 'error'); }
  }, [toast]);

  useEffect(() => { load(); }, [load]);

  return (
    <section className="panel">
      <div className="panel-head">
        <h2>Lịch sử đơn hàng (CUS-13)</h2>
        <button className="btn btn-sm" onClick={load}>Làm mới</button>
      </div>

      {orders.length === 0 ? (
        <div className="empty">Bạn chưa đặt đơn hàng nào.</div>
      ) : (
        <div className="stack">
          {orders.map(o => (
            <article key={o.id} className="order-card">
              <div className="row-between">
                <div className="row">
                  <strong className="mono">{o.code}</strong>
                  <span className={`badge ${o.status === 'Delivered' ? 'badge-brand' : o.status === 'Cancelled' ? 'badge-danger' : 'badge-accent'}`}>
                    {ORDER_STATUS_VI[o.status] || o.status}
                  </span>
                  <span className="small muted">{formatTime(o.createdAt)}</span>
                </div>
                <strong className="mono price">{formatMoney(o.total)}</strong>
              </div>
              <div className="small"><strong>{o.restaurantName}</strong> • {o.items.map(i => `${i.itemName} × ${i.quantity}`).join(', ')}</div>
              <div className="row">
                <button className="btn btn-sm" onClick={() => navigate(`/customer/tracking/${o.id}`)}>Xem chi tiết & theo dõi</button>
                {o.status === 'Delivered' && !o.review && (
                  <button className="btn btn-primary btn-sm" onClick={() => navigate(`/customer/review/${o.id}`)}>Viết đánh giá</button>
                )}
                {o.review && <span className="badge badge-brand">Đã đánh giá ★ {o.review.restaurantRating} / ★ {o.review.driverRating}</span>}
              </div>
            </article>
          ))}
        </div>
      )}
    </section>
  );
}
