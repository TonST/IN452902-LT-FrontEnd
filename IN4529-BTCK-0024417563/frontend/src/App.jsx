import React, { useEffect, useState, useCallback } from 'react';
import { api, DEMO_ACCOUNTS, formatTime } from './api/client';
import { useApp } from './context/AppContext';
import { Icon } from './components/Icons';
import ConfirmModal from './shared/components/ConfirmModal';

import Overview2x2Screen from './pages/Overview2x2Screen';
import LoginScreen from './pages/auth/LoginScreen';
import RegisterScreen from './pages/auth/RegisterScreen';

import HomeScreen from './pages/customer/HomeScreen';
import RestaurantScreen from './pages/customer/RestaurantScreen';
import CartScreen from './pages/customer/CartScreen';
import CheckoutScreen from './pages/customer/CheckoutScreen';
import OrderTrackingScreen from './pages/customer/OrderTrackingScreen';
import OrderHistoryScreen from './pages/customer/OrderHistoryScreen';
import ReviewScreen from './pages/customer/ReviewScreen';
import AccountScreen from './pages/customer/AccountScreen';

import DashboardScreen from './pages/restaurant/DashboardScreen';
import OrdersScreen from './pages/restaurant/OrdersScreen';
import MenuScreen from './pages/restaurant/MenuScreen';
import RestaurantInfoScreen from './pages/restaurant/RestaurantInfoScreen';
import StatsScreen from './pages/restaurant/StatsScreen';

import DriverAppShell from './pages/driver/DriverAppShell';
import DriverHomeScreen from './pages/driver/DriverHomeScreen';
import ActiveOrderScreen from './pages/driver/ActiveOrderScreen';
import EarningsScreen from './pages/driver/EarningsScreen';
import DriverHistoryScreen from './pages/driver/DriverHistoryScreen';

import ApprovalsScreen from './pages/admin/ApprovalsScreen';
import UsersScreen from './pages/admin/UsersScreen';
import CouponsScreen from './pages/admin/CouponsScreen';
import ShippingConfigScreen from './pages/admin/ShippingConfigScreen';
import ReportsScreen from './pages/admin/ReportsScreen';
import OrderLogsScreen from './pages/admin/OrderLogsScreen';

export default function App() {
  const { session, setSession, logout, defaultRouteForRole, route, navigate, toast, toasts, modal, closeModal, cart } = useApp();
  const [notifs, setNotifs] = useState({ unreadCount: 0, items: [] });
  const [notifOpen, setNotifOpen] = useState(false);
  const [ownedRests, setOwnedRests] = useState([]);
  const [selectedRestId, setSelectedRestId] = useState('');

  const loadNotifs = useCallback(async () => {
    if (!session?.accessToken) { setNotifs({ unreadCount: 0, items: [] }); return; }
    try { setNotifs(await api('/api/notifications')); } catch { /* ignore */ }
  }, [session]);

  const loadOwned = useCallback(async () => {
    if (session?.role !== 'Restaurant') { setOwnedRests([]); return; }
    try {
      const list = await api('/api/restaurants/me');
      setOwnedRests(list);
      setSelectedRestId(prev => (prev && list.some(r => r.id === prev)) ? prev : (list[0]?.id || ''));
    } catch (e) { toast(e.message, 'error'); }
  }, [session, toast]);

  useEffect(() => { loadNotifs(); }, [loadNotifs]);
  useEffect(() => { loadOwned(); }, [loadOwned]);
  useEffect(() => {
    if (!session?.accessToken) return;
    const t = setInterval(loadNotifs, 10000);
    return () => clearInterval(t);
  }, [session, loadNotifs]);

  async function quickLogin(acc) {
    try {
      const res = await api('/api/auth/login', {
        method: 'POST',
        body: { phone: acc.phone, password: 'FoodCL#123' },
        token: ''
      });
      setSession(res);
      toast(`Đã chuyển sang ${acc.label} (${acc.phone})`);
      navigate(defaultRouteForRole(res.role));
    } catch (e) { toast(e.message, 'error'); }
  }

  const cartCount = cart.items.reduce((s, i) => s + i.quantity, 0);
  const role = session?.role || 'Customer';
  const isOverview = route === '/overview';
  const isDriverMobileView = !isOverview && role === 'Driver' && !route.startsWith('/auth/');

  const roleMeta = role === 'Restaurant'
    ? { label: 'Chủ quán', icon: <Icon.Store size={18} />, initials: 'CQ' }
    : role === 'Driver'
    ? { label: session?.phone === '0903000002' ? 'Tài xế 2' : 'Tài xế 1', icon: <Icon.Scooter size={18} />, initials: 'TX' }
    : role === 'Admin'
    ? { label: 'Admin', icon: <Icon.Shield size={18} />, initials: 'A' }
    : { label: 'Khách hàng', icon: <Icon.User size={18} />, initials: 'KH' };

  const sidebarItems = role === 'Restaurant' ? [
    { path: '/restaurant/dashboard', label: 'Tổng quan', icon: <Icon.Home /> },
    { path: '/restaurant/orders', label: 'Đơn hàng', icon: <Icon.Order /> },
    { path: '/restaurant/stats', label: 'Doanh thu', icon: <Icon.Chart /> },
    { path: '/restaurant/menu', label: 'Quản lý menu', icon: <Icon.Menu /> },
    { path: '/restaurant/info', label: 'Cài đặt', icon: <Icon.Settings /> }
  ] : role === 'Driver' ? [
    { path: '/driver/home', label: 'Đơn nhận', icon: <Icon.Order /> },
    { path: '/driver/active', label: 'Lộ trình', icon: <Icon.Route /> },
    { path: '/driver/earnings', label: 'Thu nhập', icon: <Icon.Wallet /> },
    { path: '/driver/history', label: 'Lịch sử', icon: <Icon.Settings /> }
  ] : role === 'Admin' ? [
    { path: '/admin/reports', label: 'Thống kê', icon: <Icon.Chart /> },
    { path: '/admin/users', label: 'Quản lý người dùng', icon: <Icon.Users /> },
    { path: '/admin/approvals', label: 'Duyệt quán & tài xế', icon: <Icon.Store /> },
    { path: '/admin/coupons', label: 'Mã giảm giá', icon: <Icon.Tag /> },
    { path: '/admin/shipping', label: 'Phí ship km', icon: <Icon.Settings /> },
    { path: '/admin/logs', label: 'Nhật ký đơn', icon: <Icon.Order /> }
  ] : [
    { path: '/customer/home', label: 'Trang chủ', icon: <Icon.Home /> },
    { path: '/customer/cart', label: 'Giỏ hàng', icon: <Icon.Cart />, badge: cartCount || null },
    ...(session?.role === 'Customer' ? [
      { path: '/customer/tracking', label: 'Đơn hàng', icon: <Icon.Order /> },
      { path: '/customer/history', label: 'Lịch sử', icon: <Icon.Chart /> },
      { path: '/customer/account', label: 'Ví & Cài đặt', icon: <Icon.Wallet /> }
    ] : [])
  ];

  function renderScreen() {
    if (route === '/auth/login') return <LoginScreen />;
    if (route === '/auth/register') return <RegisterScreen />;

    if (route === '/customer/home' || route === '/') return <HomeScreen />;
    if (route.startsWith('/customer/restaurant/')) return <RestaurantScreen restaurantId={route.replace('/customer/restaurant/', '')} />;
    if (route === '/customer/cart') return <CartScreen />;
    if (route === '/customer/checkout') return <CheckoutScreen />;
    if (route === '/customer/tracking') return <OrderTrackingScreen />;
    if (route.startsWith('/customer/tracking/')) return <OrderTrackingScreen orderId={route.replace('/customer/tracking/', '')} />;
    if (route === '/customer/history') return <OrderHistoryScreen />;
    if (route.startsWith('/customer/review/')) return <ReviewScreen orderId={route.replace('/customer/review/', '')} />;
    if (route === '/customer/account') return <AccountScreen />;

    const activeRest = ownedRests.find(r => r.id === selectedRestId);
    if (route === '/restaurant/dashboard') return <DashboardScreen restaurantId={selectedRestId} owned={ownedRests} onSelectRestaurant={setSelectedRestId} />;
    if (route === '/restaurant/orders') return <OrdersScreen restaurantId={selectedRestId} />;
    if (route === '/restaurant/menu') return <MenuScreen restaurant={activeRest} onReload={loadOwned} />;
    if (route === '/restaurant/info') return <RestaurantInfoScreen restaurant={activeRest} onReload={loadOwned} />;
    if (route === '/restaurant/stats') return <StatsScreen restaurantId={selectedRestId} />;

    if (route === '/driver/home') return <DriverHomeScreen />;
    if (route === '/driver/active') return <ActiveOrderScreen />;
    if (route === '/driver/earnings') return <EarningsScreen />;
    if (route === '/driver/history') return <DriverHistoryScreen />;

    if (route === '/admin/approvals') return <ApprovalsScreen />;
    if (route === '/admin/users') return <UsersScreen />;
    if (route === '/admin/coupons') return <CouponsScreen />;
    if (route === '/admin/shipping') return <ShippingConfigScreen />;
    if (route === '/admin/reports') return <ReportsScreen />;
    if (route === '/admin/logs') return <OrderLogsScreen />;

    return <HomeScreen />;
  }

  return (
    <>
      {/* Global Role Switcher + 2x2 Overview Switch */}
      <header className="global-bar">
        <div className="global-bar-inner">
          <button type="button" className="brand-home-btn" onClick={() => navigate('/overview')}>
            <strong className="brand-home-title">FoodCaoLanh</strong>
            <span className="badge badge-brand">ĐT18 • FoodHub Cao Lãnh</span>
          </button>

          <div className="demo-strip">
            <button className={`pill ${isOverview ? 'active' : ''}`} onClick={() => navigate('/overview')}>
              <Icon.Grid size={14} /> 4 góc nhìn (2×2)
            </button>
            {DEMO_ACCOUNTS.map(acc => (
              <button
                key={acc.key}
                className={`pill ${!isOverview && session?.phone === acc.phone ? 'active' : ''}`}
                onClick={() => quickLogin(acc)}
              >
                {acc.label}
              </button>
            ))}
          </div>

          <div className="row">
            <a className="btn btn-sm" href="http://localhost:5200/swagger" target="_blank" rel="noreferrer">Swagger API</a>
            {session ? (
              <button className="btn btn-sm" onClick={logout}>Đăng xuất</button>
            ) : (
              <button className="btn btn-primary btn-sm" onClick={() => navigate('/auth/login')}>Đăng nhập</button>
            )}
          </div>
        </div>
      </header>

      <main className="shell-outer">
        {isOverview ? (
          <Overview2x2Screen />
        ) : isDriverMobileView ? (
          <DriverAppShell notifs={notifs} onReloadNotifs={loadNotifs} />
        ) : (
          <div className="app-window">
            {/* Portal Window Header matching mockup */}
            <div className="window-header">
              <div className="row">
                <span className="role-header-pill">
                  {roleMeta.icon} {roleMeta.label}
                </span>
                {session && <span className="small muted">{session.fullName} ({session.phone})</span>}
              </div>

              <div className="window-header-right">
                {role === 'Restaurant' && ownedRests.length > 1 && (
                  <select
                    value={selectedRestId}
                    onChange={e => setSelectedRestId(e.target.value)}
                    style={{ padding: '6px 10px', borderRadius: 10, border: '1px solid var(--border)', font: 'inherit', fontSize: 12.5 }}
                  >
                    {ownedRests.map(r => <option key={r.id} value={r.id}>{r.name}</option>)}
                  </select>
                )}

                <div className="notif-wrap">
                  <button
                    className="bell-btn"
                    title="Thông báo"
                    onClick={async () => {
                      const next = !notifOpen;
                      setNotifOpen(next);
                      if (next && session && notifs.unreadCount > 0) {
                        await api('/api/notifications/read-all', { method: 'POST' });
                        loadNotifs();
                      }
                    }}
                  >
                    <Icon.Bell size={19} />
                    {notifs.unreadCount > 0 && <span className="bell-dot" />}
                  </button>
                  {notifOpen && (
                    <div className="notif-pop">
                      <div className="row-between" style={{ marginBottom: 8 }}>
                        <strong>Thông báo</strong>
                        <button type="button" className="btn btn-sm" onClick={() => setNotifOpen(false)}>Đóng</button>
                      </div>
                      {notifs.items.length === 0 ? <div className="small muted">Chưa có thông báo nào.</div> : notifs.items.map(n => (
                        <div key={n.id} className={`notif-item ${!n.isRead ? 'unread' : ''}`}>
                          <strong>{n.title}</strong>
                          <div>{n.body}</div>
                          <div className="muted" style={{ fontSize: 11 }}>{formatTime(n.createdAt)}</div>
                        </div>
                      ))}
                    </div>
                  )}
                </div>

                <div className="avatar-circle" title={session?.fullName || 'Khách'}>
                  {roleMeta.initials}
                </div>
              </div>
            </div>

            {/* Left Sidebar + Workspace matching mockup */}
            <div className="window-body">
              <aside className="sidebar">
                {sidebarItems.map(item => {
                  const active = route === item.path
                    || (item.path === '/customer/tracking' && route.startsWith('/customer/tracking/'))
                    || (item.path === '/customer/home' && route.startsWith('/customer/restaurant/'));
                  return (
                    <button
                      key={item.path}
                      className={`nav-item ${active ? 'active' : ''}`}
                      onClick={() => navigate(item.path)}
                    >
                      {item.icon}
                      <span>{item.label}</span>
                      {item.badge ? <span className="nav-badge">{item.badge}</span> : null}
                    </button>
                  );
                })}
              </aside>

              <section className="workspace">
                {renderScreen()}
              </section>
            </div>
          </div>
        )}
      </main>

      <div className="toast-box">
        {toasts.map(t => <div key={t.id} className={`toast ${t.type}`}>{t.msg}</div>)}
      </div>

      <ConfirmModal modal={modal} onClose={closeModal} />
    </>
  );
}
