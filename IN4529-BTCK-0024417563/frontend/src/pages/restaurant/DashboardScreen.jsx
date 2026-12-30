import React, { useEffect, useState, useCallback, useRef } from 'react';
import { api, formatMoney, ORDER_STATUS_VI, playOrderChime } from '../../api/client';
import { useApp } from '../../context/AppContext';
import { Icon } from '../../components/Icons';
import { RevenueAreaChart } from '../../components/MiniCharts';

/**
 * Tổng quan Chủ quán: 3 KPI Card + Biểu đồ doanh thu + Đơn hàng gần đây có chuông báo (RES-05)
 */
export default function DashboardScreen({ restaurantId, owned, onSelectRestaurant }) {
  const { navigate, toast } = useApp();
  const [orders, setOrders] = useState([]);
  const [stats, setStats] = useState(null);
  const prevPending = useRef(-1);

  const load = useCallback(async () => {
    if (!restaurantId) return;
    try {
      const [ords, st] = await Promise.all([
        api(`/api/restaurants/me/orders?restaurantId=${restaurantId}`),
        api(`/api/restaurants/me/statistics?restaurantId=${restaurantId}&period=all`)
      ]);
      const pCount = ords.filter(o => o.status === 'Pending').length;
      if (prevPending.current >= 0 && pCount > prevPending.current) {
        playOrderChime();
        toast('Có đơn hàng mới gửi tới quán!', 'warn');
      }
      prevPending.current = pCount;
      setOrders(ords);
      setStats(st);
    } catch (e) { toast(e.message, 'error'); }
  }, [restaurantId, toast]);

  useEffect(() => { load(); }, [load]);
  useEffect(() => {
    const t = setInterval(load, 8000);
    return () => clearInterval(t);
  }, [load]);

  const current = owned.find(r => r.id === restaurantId);
  const recentOrders = orders.slice(0, 5);

  return (
    <div className="stack">
      {/* 3 KPI Cards matching mockup */}
      <div className="kpi-grid">
        <div className="kpi-card">
          <div className="kpi-icon green"><Icon.Chart size={20} /></div>
          <div>
            <div className="kpi-label">Doanh thu quán</div>
            <div className="kpi-value">{formatMoney(stats?.totalRevenue || 0)}</div>
            <div className="kpi-trend">Tổng doanh thu tích lũy</div>
          </div>
        </div>
        <div className="kpi-card">
          <div className="kpi-icon blue"><Icon.Cart size={20} /></div>
          <div>
            <div className="kpi-label">Tổng đơn hàng</div>
            <div className="kpi-value">{stats?.totalOrders || orders.length}</div>
            <div className="kpi-trend">↑ {stats?.deliveredOrders || 0} đã giao</div>
          </div>
        </div>
        <div className="kpi-card">
          <div className="kpi-icon purple"><Icon.Users size={20} /></div>
          <div>
            <div className="kpi-label">Món đang mở bán</div>
            <div className="kpi-value">{current?.menuItems.filter(m => m.isAvailable).length || 0}</div>
            <div className="kpi-trend">{current?.isAccepting ? '● Đang nhận đơn' : '○ Đang tạm ngưng'}</div>
          </div>
        </div>
      </div>

      {/* Biểu đồ doanh thu + Đơn hàng gần đây */}
      <div className="two-col">
        <section className="panel">
          <div className="panel-head">
            <h3>Biểu đồ doanh thu</h3>
            <div className="row">
              {owned.length > 1 && (
                <select value={restaurantId} onChange={e => onSelectRestaurant(e.target.value)} style={{ padding: '4px 8px', borderRadius: 8, border: '1px solid var(--border)', font: 'inherit', fontSize: 12 }}>
                  {owned.map(r => <option key={r.id} value={r.id}>{r.name}</option>)}
                </select>
              )}
              <span className="badge badge-neutral">7 ngày</span>
            </div>
          </div>
          <RevenueAreaChart />
          <div className="row-between" style={{ marginTop: 10 }}>
            <span className="small muted">Tự động phát chuông báo khi có đơn mới</span>
            <button type="button" className="btn btn-sm" onClick={() => playOrderChime()}><Icon.Bell size={14} /> Thử chuông báo</button>
          </div>
        </section>

        <section className="panel">
          <div className="panel-head">
            <h3>Đơn hàng gần đây</h3>
            <button className="btn btn-sm" style={{ border: 'none', color: 'var(--brand)' }} onClick={() => navigate('/restaurant/orders')}>Xem tất cả →</button>
          </div>
          {recentOrders.length === 0 ? (
            <div className="empty">Chưa có đơn hàng nào gửi tới quán này.</div>
          ) : (
            <div>
              {recentOrders.map(o => (
                <button key={o.id} type="button" className="recent-row" onClick={() => navigate('/restaurant/orders')}>
                  <img className="recent-thumb" src={current?.coverImage} alt="" />
                  <div style={{ flex: 1, minWidth: 0 }}>
                    <div className="mono" style={{ fontWeight: 700, fontSize: 13 }}>#{o.code.slice(-4)} • {o.customerName}</div>
                    <div className="small muted">{o.items.length} món • {formatMoney(o.total)}</div>
                  </div>
                  <span className={`badge ${o.status === 'Delivered' ? 'badge-brand' : o.status === 'Cancelled' ? 'badge-danger' : 'badge-blue'}`}>
                    {ORDER_STATUS_VI[o.status] || o.status}
                  </span>
                </button>
              ))}
            </div>
          )}
        </section>
      </div>
    </div>
  );
}
