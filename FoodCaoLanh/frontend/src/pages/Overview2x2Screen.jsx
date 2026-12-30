import React, { useEffect, useState } from 'react';
import { api, DEMO_ACCOUNTS } from '../api/client';
import { useApp } from '../context/AppContext';
import { Icon } from '../components/Icons';
import { AdminDualChart, DeliveryIllustration, RevenueAreaChart } from '../components/MiniCharts';

/**
 * Chế độ "Tổng quan 4 phân hệ (2x2)" — Trực quan hóa đồng thời cả 4 góc nhìn
 * (Khách hàng | Chủ quán | Tài xế 1 | Admin), lấy dữ liệu thật từ Backend.
 */
export default function Overview2x2Screen() {
  const { setSession, navigate, toast, defaultRouteForRole } = useApp();
  const [restaurants, setRestaurants] = useState([]);

  useEffect(() => {
    api('/api/restaurants', { token: '' }).then(setRestaurants).catch(() => {});
  }, []);

  async function enterPortal(roleKey, targetPath) {
    const acc = DEMO_ACCOUNTS.find(a => a.key === roleKey);
    if (!acc) return;
    try {
      const res = await api('/api/auth/login', {
        method: 'POST',
        body: { phone: acc.phone, password: 'FoodCL#123' },
        token: ''
      });
      setSession(res);
      toast(`Đang mở phân hệ ${acc.label} (${acc.phone})`);
      navigate(targetPath || defaultRouteForRole(res.role));
    } catch (e) { toast(e.message, 'error'); }
  }

  const promos = restaurants.slice(0, 4);

  return (
    <div className="overview-2x2">
      {/* 1. KHÁCH HÀNG */}
      <button type="button" className="mini-window" onClick={() => enterPortal('customer', '/customer/home')}>
        <div className="window-header">
          <span className="role-header-pill">
            <Icon.User size={16} /> Khách hàng
          </span>
          <div className="row">
            <span className="bell-btn"><Icon.Bell size={16} /><span className="bell-dot" /></span>
            <span className="avatar-circle">KH</span>
          </div>
        </div>
        <div className="mini-body">
          <div className="mini-side">
            <div className="mini-nav active"><Icon.Home size={14} /> Trang chủ</div>
            <div className="mini-nav"><Icon.Order size={14} /> Đơn hàng</div>
            <div className="mini-nav"><Icon.Wallet size={14} /> Ví của tôi</div>
            <div className="mini-nav"><Icon.Settings size={14} /> Cài đặt</div>
          </div>
          <div className="mini-content stack" style={{ gap: 10 }}>
            <div className="hero-banner" style={{ padding: '14px 16px', marginBottom: 0, gridTemplateColumns: '1.25fr 0.75fr' }}>
              <div>
                <div style={{ fontSize: 16, fontWeight: 800, lineHeight: 1.2 }}>Đặt món nhanh<br />Giao tận nơi</div>
                <div style={{ fontSize: 12, opacity: 0.92, margin: '4px 0 8px' }}>Thưởng thức món ngon mọi lúc, mọi nơi!</div>
                <span className="hero-cta" style={{ padding: '6px 12px', fontSize: 12 }}>Đặt ngay →</span>
              </div>
              <DeliveryIllustration compact />
            </div>
            <div>
              <div className="row-between" style={{ marginBottom: 6 }}>
                <strong className="small">Ưu đãi hôm nay ({restaurants.length} quán)</strong>
                <span className="small text-brand" style={{ fontWeight: 700 }}>Xem tất cả →</span>
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 6 }}>
                {promos.map((r, i) => (
                  <div key={r.id} style={{ position: 'relative', borderRadius: 8, overflow: 'hidden', border: '1px solid var(--border)' }}>
                    <img src={r.coverImage} alt={r.name} style={{ width: '100%', height: 56, objectFit: 'cover', display: 'block' }} />
                    {i === 0 && <span className="promo-tag" style={{ top: 4, right: 4, padding: '1px 5px' }}>-15K</span>}
                  </div>
                ))}
              </div>
            </div>
          </div>
        </div>
      </button>

      {/* 2. CHỦ QUÁN */}
      <button type="button" className="mini-window" onClick={() => enterPortal('restaurant', '/restaurant/dashboard')}>
        <div className="window-header">
          <span className="role-header-pill">
            <Icon.Store size={16} /> Chủ quán
          </span>
          <div className="row">
            <span className="bell-btn"><Icon.Bell size={16} /><span className="bell-dot" /></span>
            <span className="avatar-circle">CQ</span>
          </div>
        </div>
        <div className="mini-body">
          <div className="mini-side">
            <div className="mini-nav active"><Icon.Home size={14} /> Tổng quan</div>
            <div className="mini-nav"><Icon.Order size={14} /> Đơn hàng</div>
            <div className="mini-nav"><Icon.Chart size={14} /> Doanh thu</div>
            <div className="mini-nav"><Icon.Menu size={14} /> Quản lý menu</div>
            <div className="mini-nav"><Icon.Settings size={14} /> Cài đặt</div>
          </div>
          <div className="mini-content stack" style={{ gap: 10 }}>
            <div className="grid-3" style={{ gap: 8 }}>
              <div className="stat" style={{ padding: 8 }}>
                <div className="stat-label">Danh mục quán</div>
                <div style={{ fontSize: 14, fontWeight: 800 }}>{restaurants.length || 6} quán</div>
                <div className="kpi-trend">Đang mở bán</div>
              </div>
              <div className="stat" style={{ padding: 8 }}>
                <div className="stat-label">Đơn hàng</div>
                <div style={{ fontSize: 14, fontWeight: 800 }}>Trực tuyến</div>
                <div className="kpi-trend icon-inline"><Icon.Bell size={12} /> Chuông báo</div>
              </div>
              <div className="stat" style={{ padding: 8 }}>
                <div className="stat-label">Khách hàng</div>
                <div style={{ fontSize: 14, fontWeight: 800 }}>★ 5.0</div>
                <div className="kpi-trend">Đánh giá thật</div>
              </div>
            </div>
            <div className="panel" style={{ padding: 10 }}>
              <div className="row-between" style={{ marginBottom: 4 }}>
                <strong className="small">Biểu đồ doanh thu</strong>
                <span className="badge badge-neutral">7 ngày</span>
              </div>
              <RevenueAreaChart height={105} />
            </div>
          </div>
        </div>
      </button>

      {/* 3. TÀI XẾ CAO LÃNH */}
      <button type="button" className="mini-window" onClick={() => enterPortal('driver1', '/driver/home')}>
        <div className="window-header">
          <span className="role-header-pill">
            <Icon.Scooter size={16} /> Tài xế Cao Lãnh
          </span>
          <div className="row">
            <span className="badge badge-brand">Google Maps</span>
            <span className="avatar-circle">TX</span>
          </div>
        </div>
        <div className="drv-mini-preview">
          <div className="drv-mini-tabs">
            <div className="drv-mini-tab-active">FREE-PICK</div>
            <div className="drv-mini-tab">ĐANG LÀM</div>
          </div>
          <div className="drv-mini-map">
            <div className="row-between">
              <span className="badge badge-brand drv-mini-badge icon-inline">
                <Icon.Pin size={12} /> Quảng trường Văn Miếu • Cao Lãnh
              </span>
              <span className="badge badge-neutral drv-mini-badge">QL30</span>
            </div>
            <div className="row-between drv-mini-footer">
              <span>Co.opmart Cao Lãnh • KDL Mỹ Phước Thành</span>
              <span>Google Maps</span>
            </div>
          </div>
          <div className="drv-mini-slider-wrap">
            <div className="drv-mini-slider">
              <span className="drv-mini-knob">›</span>
              Sẵn sàng hoạt động
            </div>
          </div>
        </div>
      </button>

      {/* 4. ADMIN */}
      <button type="button" className="mini-window" onClick={() => enterPortal('admin', '/admin/reports')}>
        <div className="window-header">
          <span className="role-header-pill">
            <Icon.Shield size={16} /> Admin
          </span>
          <div className="row">
            <span className="bell-btn"><Icon.Bell size={16} /><span className="bell-dot" /></span>
            <span className="avatar-circle">A</span>
          </div>
        </div>
        <div className="mini-body">
          <div className="mini-side">
            <div className="mini-nav active"><Icon.Chart size={14} /> Thống kê</div>
            <div className="mini-nav"><Icon.Users size={14} /> Người dùng</div>
            <div className="mini-nav"><Icon.Store size={14} /> Duyệt quán</div>
            <div className="mini-nav"><Icon.Tag size={14} /> Mã giảm giá</div>
            <div className="mini-nav"><Icon.Settings size={14} /> Cài đặt HT</div>
          </div>
          <div className="mini-content stack" style={{ gap: 10 }}>
            <div className="grid-3" style={{ gap: 8 }}>
              <div className="stat" style={{ padding: 8 }}>
                <div className="stat-label">Tổng người dùng</div>
                <div style={{ fontSize: 14, fontWeight: 800 }}>8 TK</div>
                <div className="kpi-trend">4 vai trò</div>
              </div>
              <div className="stat" style={{ padding: 8 }}>
                <div className="stat-label">Tổng quán</div>
                <div style={{ fontSize: 14, fontWeight: 800 }}>6 + 1 chờ</div>
                <div className="kpi-trend">Chờ duyệt</div>
              </div>
              <div className="stat" style={{ padding: 8 }}>
                <div className="stat-label">Tổng tài xế</div>
                <div style={{ fontSize: 14, fontWeight: 800 }}>3 + 1 chờ</div>
                <div className="kpi-trend">Hoạt động</div>
              </div>
            </div>
            <div className="panel" style={{ padding: 10 }}>
              <div className="row-between" style={{ marginBottom: 4 }}>
                <strong className="small">Thống kê tổng quan</strong>
                <span className="small">
                  <span className="legend-rev">● Doanh thu</span>{' '}
                  <span className="legend-ord">● Đơn hàng</span>
                </span>
              </div>
              <AdminDualChart height={105} />
            </div>
          </div>
        </div>
      </button>
    </div>
  );
}
