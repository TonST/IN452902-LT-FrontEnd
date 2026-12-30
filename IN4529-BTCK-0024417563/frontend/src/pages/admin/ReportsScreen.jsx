import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, ORDER_STATUS_VI } from '../../api/client';
import { useApp } from '../../context/AppContext';
import { Icon } from '../../components/Icons';

/**
 * Màn hình Thống kê tổng quan Admin & Phân tích Dapper Raw SQL (Chức năng mở rộng MR2).
 */
export default function ReportsScreen() {
  const { navigate, toast } = useApp();
  const [summary, setSummary] = useState(null);
  const [analytics, setAnalytics] = useState(null);

  const load = useCallback(async () => {
    try {
      const [sum, ana] = await Promise.all([
        api('/api/admin/reports/summary'),
        api('/api/admin/reports/analytics')
      ]);
      setSummary(sum);
      setAnalytics(ana);
    } catch (e) { toast(e.message, 'error'); }
  }, [toast]);

  useEffect(() => { load(); }, [load]);

  if (!summary) return <div className="panel"><div className="empty">Đang tải thống kê tổng quan...</div></div>;

  const maxStatusCount = Math.max(1, ...(analytics?.statusBreakdown?.map(s => s.orderCount) || [1]));

  return (
    <div className="stack">
      <div className="kpi-grid">
        <div className="kpi-card">
          <div className="kpi-icon blue"><Icon.Users size={20} /></div>
          <div>
            <div className="kpi-label">Tổng người dùng</div>
            <div className="kpi-value">{summary.totalCustomers + summary.approvedDrivers + summary.approvedRestaurants}</div>
            <div className="kpi-trend">{summary.totalCustomers} khách hàng hoạt động</div>
          </div>
        </div>
        <div className="kpi-card">
          <div className="kpi-icon green"><Icon.Store size={20} /></div>
          <div>
            <div className="kpi-label">Quán ăn Cao Lãnh</div>
            <div className="kpi-value">{summary.approvedRestaurants}</div>
            <div className="kpi-trend">{summary.pendingRestaurants} hồ sơ chờ duyệt</div>
          </div>
        </div>
        <div className="kpi-card">
          <div className="kpi-icon purple"><Icon.Scooter size={20} /></div>
          <div>
            <div className="kpi-label">Đội ngũ shipper</div>
            <div className="kpi-value">{summary.approvedDrivers}</div>
            <div className="kpi-trend">● {summary.onlineDrivers} đang trực tuyến</div>
          </div>
        </div>
      </div>

      <div className="grid-4">
        <div className="stat"><div className="stat-label">Tổng đơn hàng</div><div className="stat-val">{summary.totalOrders}</div></div>
        <div className="stat"><div className="stat-label">Giao thành công</div><div className="stat-val" style={{ color: 'var(--brand)' }}>{summary.deliveredOrders}</div></div>
        <div className="stat"><div className="stat-label">Tổng doanh thu GMV</div><div className="stat-val mono" style={{ color: 'var(--accent)' }}>{formatMoney(summary.totalGmv)}</div></div>
        <div className="stat"><div className="stat-label">Tổng phí ship</div><div className="stat-val mono">{formatMoney(summary.totalShippingRevenue)}</div></div>
      </div>

      {analytics && (
        <>
          <div className="grid-2">
            <section className="panel stack">
              <div className="panel-head">
                <div>
                  <h3>Phân bổ trạng thái đơn hàng</h3>
                  <div className="small muted">Truy vấn trực tiếp: <span className="mono">{analytics.queryEngine}</span></div>
                </div>
                <button className="btn btn-sm" onClick={load}>Làm mới</button>
              </div>
              <div className="stack" style={{ gap: 8 }}>
                {analytics.statusBreakdown.map(row => (
                  <div key={row.status}>
                    <div className="row-between small">
                      <strong>{ORDER_STATUS_VI[row.status] || row.status}</strong>
                      <span className="mono">{row.orderCount} đơn • {formatMoney(row.totalAmount)}</span>
                    </div>
                    <div className="bar-track">
                      <div className="bar-fill" style={{ width: `${Math.round((row.orderCount / maxStatusCount) * 100)}%` }} />
                    </div>
                  </div>
                ))}
              </div>
            </section>

            <section className="panel stack">
              <div className="panel-head">
                <div>
                  <h3>Tỷ trọng phương thức thanh toán</h3>
                  <div className="small muted">Tổng hợp GROUP BY bằng Dapper SQL tham số hóa</div>
                </div>
              </div>
              <div className="stack" style={{ gap: 10 }}>
                {analytics.paymentBreakdown.map(row => (
                  <div key={row.paymentMethod} className="order-card row-between">
                    <div>
                      <strong>{row.paymentMethod === 'COD' ? 'Tiền mặt (COD)' : 'Ví nội bộ FoodCaoLanh'}</strong>
                      <div className="small muted">{row.orderCount} đơn hàng</div>
                    </div>
                    <strong className="mono price">{formatMoney(row.totalAmount)}</strong>
                  </div>
                ))}
              </div>
            </section>
          </div>

          <section className="panel">
            <div className="panel-head">
              <h3>Bảng xếp hạng doanh thu quán ăn (Dapper LEFT JOIN)</h3>
              <span className="badge badge-brand">{analytics.topRestaurants.length} quán</span>
            </div>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Quán ăn</th><th>Tổng đơn</th><th>Đã giao</th><th>Doanh thu</th><th>Đánh giá</th></tr></thead>
                <tbody>
                  {analytics.topRestaurants.map(r => (
                    <tr key={r.restaurantId}>
                      <td><strong>{r.restaurantName}</strong></td>
                      <td className="mono">{r.totalOrders}</td>
                      <td className="mono">{r.deliveredOrders}</td>
                      <td className="mono price">{formatMoney(r.revenue)}</td>
                      <td><span className="badge badge-warn">★ {r.avgRating}</span></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          <section className="panel">
            <div className="panel-head">
              <h3>Hiệu suất shipper giao hàng (Dapper Analytics)</h3>
              <span className="badge badge-brand">Giới hạn 2 đơn/lượt (QT02)</span>
            </div>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Tài xế</th><th>Biển số</th><th>Đang giữ</th><th>Chuyến hoàn thành</th><th>Thu nhập ship</th><th>Đánh giá</th></tr></thead>
                <tbody>
                  {analytics.topDrivers.map(d => (
                    <tr key={d.driverId}>
                      <td><strong>{d.driverName}</strong></td>
                      <td className="mono">{d.plateNumber}</td>
                      <td><span className={`badge ${d.activeOrders >= 2 ? 'badge-warn' : 'badge-neutral'}`}>{d.activeOrders}/2 đơn</span></td>
                      <td className="mono">{d.completedTrips}</td>
                      <td className="mono price">{formatMoney(d.totalShippingEarnings)}</td>
                      <td><span className="badge badge-warn">★ {d.avgRating}</span></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        </>
      )}

      <div className="row">
        <button className="btn btn-primary btn-sm" onClick={() => navigate('/admin/approvals')}>
          Duyệt hồ sơ chờ ({summary.pendingRestaurants + summary.pendingDrivers})
        </button>
        <button className="btn btn-sm" onClick={() => navigate('/admin/logs')}>Xem nhật ký trạng thái đơn</button>
      </div>
    </div>
  );
}
