import React, { useEffect, useState } from 'react';
import { api, formatMoney } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Đánh giá quán & tài xế sau khi hoàn tất đơn (CUS-14)
 */
export default function ReviewScreen({ orderId }) {
  const { navigate, toast } = useApp();
  const [order, setOrder] = useState(null);
  const [restaurantRating, setRestaurantRating] = useState(5);
  const [driverRating, setDriverRating] = useState(5);
  const [comment, setComment] = useState('');

  useEffect(() => {
    if (!orderId) return;
    api(`/api/orders/${orderId}`).then(setOrder).catch(e => toast(e.message, 'error'));
  }, [orderId, toast]);

  async function handleSubmit(e) {
    e.preventDefault();
    try {
      await api(`/api/orders/${orderId}/review`, {
        method: 'POST',
        body: { restaurantRating: Number(restaurantRating), driverRating: Number(driverRating), comment }
      });
      toast('Đã gửi đánh giá thành công! Cảm ơn bạn.');
      navigate(`/customer/tracking/${orderId}`);
    } catch (err) {
      toast(err.message, 'error');
    }
  }

  return (
    <section className="panel" style={{ maxWidth: 540, margin: '0 auto' }}>
      <div className="panel-head">
        <h2>Đánh giá đơn hàng (CUS-14)</h2>
        <button className="btn btn-sm" onClick={() => navigate('/customer/history')}>← Quay lại</button>
      </div>

      {order && (
        <div className="note-bar" style={{ marginBottom: 14 }}>
          Đơn <strong className="mono">{order.code}</strong> • Quán <strong>{order.restaurantName}</strong> • Tài xế <strong>{order.driverName || '—'}</strong> • {formatMoney(order.total)}
        </div>
      )}

      <form onSubmit={handleSubmit} className="stack">
        <div className="field">
          <label>Điểm đánh giá quán ăn (1 – 5 sao)</label>
          <select value={restaurantRating} onChange={e => setRestaurantRating(e.target.value)}>
            {[5, 4, 3, 2, 1].map(n => <option key={n} value={n}>{n} sao {'★'.repeat(n)}</option>)}
          </select>
        </div>
        <div className="field">
          <label>Điểm đánh giá tài xế (1 – 5 sao)</label>
          <select value={driverRating} onChange={e => setDriverRating(e.target.value)}>
            {[5, 4, 3, 2, 1].map(n => <option key={n} value={n}>{n} sao {'★'.repeat(n)}</option>)}
          </select>
        </div>
        <div className="field">
          <label>Nhận xét chi tiết</label>
          <textarea rows="4" required value={comment} onChange={e => setComment(e.target.value)} placeholder="Chia sẻ trải nghiệm món ăn và tốc độ giao hàng..." />
        </div>
        <button type="submit" className="btn btn-primary btn-block">Gửi đánh giá</button>
      </form>
    </section>
  );
}
