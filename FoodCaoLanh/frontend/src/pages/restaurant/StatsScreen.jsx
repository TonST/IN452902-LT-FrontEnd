import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, formatTime } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Thống kê doanh thu (ngày/tuần/tháng) & Trả lời đánh giá khách (RES-08, RES-09)
 */
export default function StatsScreen({ restaurantId }) {
  const { toast } = useApp();
  const [period, setPeriod] = useState('all');
  const [stats, setStats] = useState(null);
  const [replyMap, setReplyMap] = useState({});

  const load = useCallback(async () => {
    if (!restaurantId) return;
    try { setStats(await api(`/api/restaurants/me/statistics?restaurantId=${restaurantId}&period=${period}`)); }
    catch (e) { toast(e.message, 'error'); }
  }, [restaurantId, period, toast]);

  useEffect(() => { load(); }, [load]);

  async function replyReview(reviewId) {
    const reply = replyMap[reviewId]?.trim();
    if (!reply) return;
    try {
      await api(`/api/restaurants/me/reviews/${reviewId}/reply`, { method: 'POST', body: { reply } });
      toast('Đã gửi phản hồi đánh giá cho khách hàng.');
      load();
    } catch (e) { toast(e.message, 'error'); }
  }

  if (!stats) return <div className="panel"><div className="empty">Đang tải thống kê...</div></div>;

  return (
    <div className="stack">
      <div className="row">
        {[['all', 'Tất cả'], ['day', 'Hôm nay'], ['week', '7 ngày qua'], ['month', '30 ngày qua']].map(([k, lbl]) => (
          <button key={k} className={`pill ${period === k ? 'active' : ''}`} onClick={() => setPeriod(k)}>{lbl}</button>
        ))}
      </div>

      <div className="grid-4">
        <div className="stat"><div className="stat-label">Tổng đơn</div><div className="stat-val">{stats.totalOrders}</div></div>
        <div className="stat"><div className="stat-label">Đơn giao thành công</div><div className="stat-val" style={{ color: 'var(--brand)' }}>{stats.deliveredOrders}</div></div>
        <div className="stat"><div className="stat-label">Doanh thu quán</div><div className="stat-val" style={{ color: 'var(--accent)' }}>{formatMoney(stats.totalRevenue)}</div></div>
        <div className="stat"><div className="stat-label">Đơn bị hủy</div><div className="stat-val" style={{ color: 'var(--danger)' }}>{stats.cancelledOrders}</div></div>
      </div>

      <div className="grid-2">
        <section className="panel">
          <div className="panel-head"><h3>Món bán chạy nhất</h3></div>
          {stats.topItems.length === 0 ? <div className="empty">Chưa có đơn hoàn tất trong kỳ này.</div> : (
            <table>
              <thead><tr><th>Món ăn</th><th>SL bán</th><th>Doanh thu</th></tr></thead>
              <tbody>
                {stats.topItems.map(t => (
                  <tr key={t.name}><td><strong>{t.name}</strong></td><td className="mono">{t.quantitySold}</td><td className="mono">{formatMoney(t.revenue)}</td></tr>
                ))}
              </tbody>
            </table>
          )}
        </section>

        <section className="panel">
          <div className="panel-head"><h3>Đánh giá từ khách hàng</h3></div>
          {stats.reviews.length === 0 ? <div className="empty">Chưa có đánh giá nào.</div> : stats.reviews.map(rv => (
            <div key={rv.id} style={{ padding: '10px 0', borderBottom: '1px solid var(--border)' }}>
              <div><span className="text-star">{'★'.repeat(rv.restaurantRating)}</span> • <span className="small muted">{formatTime(rv.createdAt)}</span></div>
              <p style={{ margin: '4px 0' }}>{rv.comment}</p>
              {rv.restaurantReply ? (
                <div className="note-bar">Quán đã trả lời: {rv.restaurantReply}</div>
              ) : (
                <div className="row">
                  <input style={{ flex: 1, padding: '6px 8px', border: '1px solid var(--border)', borderRadius: 6, font: 'inherit' }} placeholder="Viết phản hồi cảm ơn khách..." value={replyMap[rv.id] || ''} onChange={e => setReplyMap({ ...replyMap, [rv.id]: e.target.value })} />
                  <button className="btn btn-primary btn-sm" onClick={() => replyReview(rv.id)}>Gửi</button>
                </div>
              )}
            </div>
          ))}
        </section>
      </div>
    </div>
  );
}
