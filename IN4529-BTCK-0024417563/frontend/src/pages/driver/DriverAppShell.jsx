import React, { useEffect, useState, useCallback, useRef } from 'react';
import { api, formatMoney, formatTime, PAYMENT_METHOD_VI } from '../../api/client';
import { useApp } from '../../context/AppContext';
import { Icon } from '../../components/Icons';
import ActiveOrderScreen from './ActiveOrderScreen';
import EarningsScreen from './EarningsScreen';
import DriverHistoryScreen from './DriverHistoryScreen';

const CAO_LANH_SPOTS = [
  { name: 'Quảng trường Văn Miếu (P.1)', lat: 10.4565, lng: 105.6318 },
  { name: 'Co.opmart Cao Lãnh (P.1)', lat: 10.4539, lng: 105.6365 },
  { name: 'Chợ Cao Lãnh (P.2)', lat: 10.4570, lng: 105.6350 },
  { name: 'Khu Di Tích Nguyễn Sinh Sắc (P.4)', lat: 10.4494, lng: 105.6295 },
  { name: 'Bệnh viện Đa Khoa Cao Lãnh', lat: 10.4601, lng: 105.6242 },
  { name: 'KDL sinh thái Mỹ Phước Thành', lat: 10.4655, lng: 105.6435 },
  { name: 'Đại học Đồng Tháp (P.6)', lat: 10.4230, lng: 105.6430 }
];

function DriverLogoIcon({ size = 84 }) {
  return (
    <svg width={size} height={size} viewBox="0 0 88 88" fill="none" aria-hidden="true">
      <path
        d="M22 18C22 14.6863 24.6863 12 28 12H60C63.3137 12 66 14.6863 66 18L72 30V72C72 75.3137 69.3137 78 66 78H22C18.6863 78 16 75.3137 16 72V30L22 18Z"
        fill="var(--brand-driver)"
      />
      <rect x="33" y="19" width="22" height="6" rx="3" fill="var(--surface)" />
      <path
        d="M32 34V47C32 50.2 34 52.5 36.5 53.3V74H40.5V53.3C43 52.5 45 50.2 45 47V34H42V45H40V34H37V45H35V34H32Z"
        fill="var(--surface)"
      />
      <path
        d="M55 34C50.6 34 47.5 38.6 47.5 44.5C47.5 49.4 49.9 53.3 53 54.3V74H57V54.3C60.1 53.3 62.5 49.4 62.5 44.5C62.5 38.6 59.4 34 55 34Z"
        fill="var(--surface)"
      />
    </svg>
  );
}

function getInitials(name) {
  if (!name) return 'TX';
  const parts = name.trim().split(/\s+/);
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

export default function DriverAppShell({ notifs, onReloadNotifs }) {
  const { session, route, navigate, toast, logout } = useApp();
  const [showSplash, setShowSplash] = useState(true);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [activeSubView, setActiveSubView] = useState(null);
  const [profile, setProfile] = useState(null);
  const [available, setAvailable] = useState([]);
  const [earningsSummary, setEarningsSummary] = useState(null);
  const [ordersSheetOpen, setOrdersSheetOpen] = useState(true);
  const [selectedSpot, setSelectedSpot] = useState(CAO_LANH_SPOTS[0]);
  const [slideProgress, setSlideProgress] = useState(0);
  const [isSliding, setIsSliding] = useState(false);
  const sliderTrackRef = useRef(null);
  const prevUserIdRef = useRef(session?.userId || session?.phone);

  useEffect(() => {
    const key = session?.userId || session?.phone;
    if (key !== prevUserIdRef.current) {
      prevUserIdRef.current = key;
      setShowSplash(true);
      setDrawerOpen(false);
      setActiveSubView(null);
    }
  }, [session]);

  useEffect(() => {
    if (!showSplash) return;
    const t = setTimeout(() => setShowSplash(false), 1200);
    return () => clearTimeout(t);
  }, [showSplash]);

  useEffect(() => {
    if (!drawerOpen) return undefined;
    function onKeyDown(e) {
      if (e.key === 'Escape') setDrawerOpen(false);
    }
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [drawerOpen]);

  const loadDriverData = useCallback(async () => {
    if (!session?.accessToken) return;
    try {
      const [me, avail] = await Promise.all([
        api('/api/driver/me'),
        api('/api/driver/available-orders')
      ]);
      setProfile(me);
      setAvailable(avail || []);
      if (me?.currentLat && me?.currentLng) {
        const matched = CAO_LANH_SPOTS.find(
          s => Math.abs(s.lat - me.currentLat) < 0.002 && Math.abs(s.lng - me.currentLng) < 0.002
        );
        if (matched) {
          setSelectedSpot(matched);
        } else {
          setSelectedSpot({
            name: `Vị trí hiện tại (${me.currentLat.toFixed(4)}, ${me.currentLng.toFixed(4)})`,
            lat: me.currentLat,
            lng: me.currentLng
          });
        }
      }
    } catch (e) {
      toast(e.message, 'error');
    }
  }, [session, toast]);

  const loadEarnings = useCallback(async () => {
    if (!session?.accessToken) return;
    try {
      const data = await api('/api/driver/earnings?period=all');
      setEarningsSummary(data);
    } catch { /* ignore */ }
  }, [session]);

  useEffect(() => {
    loadDriverData();
    loadEarnings();
  }, [loadDriverData, loadEarnings]);

  useEffect(() => {
    const t = setInterval(loadDriverData, 8000);
    return () => clearInterval(t);
  }, [loadDriverData]);

  async function toggleOnline(forceState) {
    if (!profile) return;
    const nextOnline = typeof forceState === 'boolean' ? forceState : !profile.isOnline;
    try {
      await api('/api/driver/me/availability', {
        method: 'PATCH',
        body: { isOnline: nextOnline }
      });
      toast(nextOnline ? 'Đã bật Sẵn sàng hoạt động!' : 'Đã chuyển sang Tạm nghỉ.');
      setOrdersSheetOpen(true);
      await loadDriverData();
    } catch (e) {
      toast(e.message, 'error');
    }
  }

  async function updateLocation(spot) {
    try {
      await api('/api/driver/me/location', {
        method: 'PATCH',
        body: { lat: spot.lat, lng: spot.lng }
      });
      setSelectedSpot(spot);
      toast(`Đã cập nhật vị trí tới ${spot.name}`);
      await loadDriverData();
    } catch (e) {
      toast(e.message, 'error');
    }
  }

  async function acceptOrder(id) {
    try {
      const accepted = await api(`/api/driver/orders/${id}/accept`, { method: 'POST' });
      const nextCount = Math.min((profile?.activeOrderCount || 0) + 1, profile?.maxConcurrentOrders || 2);
      toast(`Nhận đơn ${accepted.code} thành công (${nextCount}/${profile?.maxConcurrentOrders || 2} đơn)!`);
      await loadDriverData();
      if (nextCount >= (profile?.maxConcurrentOrders || 2)) {
        setActiveSubView(null);
        navigate('/driver/active');
      }
    } catch (e) {
      toast(e.message, 'error');
    }
  }

  function handleSlideStart(e) {
    const clientX = e.touches ? e.touches[0].clientX : e.clientX;
    const track = sliderTrackRef.current;
    if (!track) return;
    const rect = track.getBoundingClientRect();
    const maxTravel = Math.max(rect.width - 58, 1);
    const startX = clientX;
    let moved = false;
    let currentProgress = 0;

    setIsSliding(true);

    function onMove(ev) {
      const cx = ev.touches ? ev.touches[0].clientX : ev.clientX;
      const delta = Math.max(0, Math.min(cx - startX, maxTravel));
      if (delta > 6) moved = true;
      currentProgress = delta / maxTravel;
      setSlideProgress(currentProgress);
    }

    function onEnd() {
      window.removeEventListener('mousemove', onMove);
      window.removeEventListener('mouseup', onEnd);
      window.removeEventListener('touchmove', onMove);
      window.removeEventListener('touchend', onEnd);
      setIsSliding(false);
      setSlideProgress(0);
      if (!moved || currentProgress >= 0.45) {
        toggleOnline();
      }
    }

    window.addEventListener('mousemove', onMove);
    window.addEventListener('mouseup', onEnd);
    window.addEventListener('touchmove', onMove, { passive: true });
    window.addEventListener('touchend', onEnd);
  }

  const isOnline = !!profile?.isOnline;
  const driverName = profile?.fullName || session?.fullName || 'Tài xế Cao Lãnh';
  const activeOrders = profile?.activeOrders || (profile?.activeOrder ? [profile.activeOrder] : []);
  const activeOrderCount = profile?.activeOrderCount ?? activeOrders.length;
  const maxConcurrentOrders = profile?.maxConcurrentOrders ?? 2;
  const atMaxOrders = activeOrderCount >= maxConcurrentOrders;

  const activeTab = route === '/driver/active' ? 'active' : 'freepick';
  const isRouteSubPage = route === '/driver/earnings' || route === '/driver/history';

  const mapLat = selectedSpot?.lat || 10.4565;
  const mapLng = selectedSpot?.lng || 105.6318;
  const googleMapUrl = `https://maps.google.com/maps?q=${mapLat},${mapLng}&hl=vi&z=15&output=embed`;

  function openDrawerRoute(targetRoute) {
    setDrawerOpen(false);
    setActiveSubView(null);
    navigate(targetRoute);
  }

  function openDrawerSubView(viewKey) {
    setDrawerOpen(false);
    if (isRouteSubPage) navigate('/driver/home');
    setActiveSubView(viewKey);
    if (viewKey === 'notifications' && notifs?.unreadCount > 0) {
      api('/api/notifications/read-all', { method: 'POST' })
        .then(() => onReloadNotifs?.())
        .catch(() => {});
    }
    if (viewKey === 'wallet' || viewKey === 'tier') {
      loadEarnings();
    }
  }

  function renderSubViewContent() {
    if (route === '/driver/earnings') {
      return (
        <div className="drv-subpage">
          <div className="drv-subpage-header">
            <button type="button" className="drv-back-btn" onClick={() => navigate('/driver/home')}>←</button>
            <h3>Thu nhập</h3>
          </div>
          <div className="drv-subpage-body"><EarningsScreen /></div>
        </div>
      );
    }

    if (route === '/driver/history') {
      return (
        <div className="drv-subpage">
          <div className="drv-subpage-header">
            <button type="button" className="drv-back-btn" onClick={() => navigate('/driver/home')}>←</button>
            <h3>Lịch sử đơn hàng</h3>
          </div>
          <div className="drv-subpage-body"><DriverHistoryScreen /></div>
        </div>
      );
    }

    if (activeSubView === 'destinations') {
      return (
        <div className="drv-subpage">
          <div className="drv-subpage-header">
            <button type="button" className="drv-back-btn" onClick={() => setActiveSubView(null)}>←</button>
            <h3>Điểm đến của tôi (Cao Lãnh)</h3>
          </div>
          <div className="drv-subpage-body stack">
            <div className="note-bar">
              Chọn khu vực hoạt động tại TP. Cao Lãnh để cập nhật vị trí GPS và tâm bản đồ Google Maps.
            </div>
            {CAO_LANH_SPOTS.map(spot => {
              const isSelected = Math.abs(spot.lat - mapLat) < 0.001 && Math.abs(spot.lng - mapLng) < 0.001;
              return (
                <button
                  key={spot.name}
                  type="button"
                  className={`drv-spot-card ${isSelected ? 'active' : ''}`}
                  onClick={() => { updateLocation(spot); setActiveSubView(null); }}
                >
                  <div>
                    <div style={{ fontWeight: 700, fontSize: 14 }}>{spot.name}</div>
                    <div className="small muted mono">{spot.lat.toFixed(4)}, {spot.lng.toFixed(4)}</div>
                  </div>
                  <span className="badge badge-brand">{isSelected ? 'Đang chọn' : 'Chọn'}</span>
                </button>
              );
            })}
          </div>
        </div>
      );
    }

    if (activeSubView === 'notifications') {
      return (
        <div className="drv-subpage">
          <div className="drv-subpage-header">
            <button type="button" className="drv-back-btn" onClick={() => setActiveSubView(null)}>←</button>
            <h3>Thông báo</h3>
          </div>
          <div className="drv-subpage-body stack">
            {!notifs?.items?.length ? (
              <div className="empty">Chưa có thông báo nào.</div>
            ) : notifs.items.map(n => (
              <div key={n.id} className={`drv-info-card ${!n.isRead ? 'unread' : ''}`}>
                <strong style={{ fontSize: 13.5 }}>{n.title}</strong>
                <div className="small" style={{ marginTop: 3 }}>{n.body}</div>
                <div className="muted" style={{ fontSize: 11, marginTop: 4 }}>{formatTime(n.createdAt)}</div>
              </div>
            ))}
          </div>
        </div>
      );
    }

    if (activeSubView === 'wallet') {
      return (
        <div className="drv-subpage">
          <div className="drv-subpage-header">
            <button type="button" className="drv-back-btn" onClick={() => setActiveSubView(null)}>←</button>
            <h3>Ví tài xế</h3>
          </div>
          <div className="drv-subpage-body stack">
            <div className="drv-wallet-hero">
              <div style={{ fontSize: 12.5, opacity: 0.9 }}>Tổng thu nhập phí ship tích lũy</div>
              <div style={{ fontSize: 28, fontWeight: 800, marginTop: 4 }} className="mono">
                {formatMoney(earningsSummary?.totalEarnings || 0)}
              </div>
              <div style={{ fontSize: 12, opacity: 0.9, marginTop: 6 }}>
                Tổng COD đã thu: <strong className="mono">{formatMoney(earningsSummary?.totalCodCollected || 0)}</strong>
              </div>
            </div>
            <div className="drv-info-card row-between">
              <span>Chuyến đã hoàn thành</span>
              <strong>{earningsSummary?.completedTrips || 0} chuyến</strong>
            </div>
            <button type="button" className="btn btn-primary btn-block" onClick={() => openDrawerRoute('/driver/earnings')}>
              Xem chi tiết bảng thu nhập
            </button>
          </div>
        </div>
      );
    }

    if (activeSubView === 'tier') {
      const trips = earningsSummary?.completedTrips || 0;
      const rating = earningsSummary?.avgRating || 5.0;
      const tierName = trips >= 20 ? 'Tài xế Kim Cương' : trips >= 5 ? 'Tài xế Vàng' : 'Tài xế Đối tác Xanh';
      return (
        <div className="drv-subpage">
          <div className="drv-subpage-header">
            <button type="button" className="drv-back-btn" onClick={() => setActiveSubView(null)}>←</button>
            <h3>Cấp độ</h3>
          </div>
          <div className="drv-subpage-body stack">
            <div className="drv-wallet-hero">
              <div style={{ fontSize: 12.5, opacity: 0.9 }}>Hạng hiện tại • Tài xế Cao Lãnh</div>
              <div style={{ fontSize: 22, fontWeight: 800, marginTop: 4 }}>{tierName}</div>
              <div style={{ fontSize: 13, marginTop: 6 }}>Đánh giá trung bình: ★ {rating} • {trips} chuyến</div>
            </div>
            <div className="drv-info-card">
              <strong>Quy định ghép đơn (QT02)</strong>
              <div className="small muted" style={{ marginTop: 4 }}>
                Mỗi shipper được nhận tối đa <strong>2 đơn hàng cùng lúc</strong> để đảm bảo thời gian giao món nóng hổi tại TP. Cao Lãnh.
              </div>
            </div>
          </div>
        </div>
      );
    }

    if (activeSubView === 'violations') {
      return (
        <div className="drv-subpage">
          <div className="drv-subpage-header">
            <button type="button" className="drv-back-btn" onClick={() => setActiveSubView(null)}>←</button>
            <h3>Điểm vi phạm</h3>
          </div>
          <div className="drv-subpage-body stack">
            <div className="drv-info-card" style={{ textAlign: 'center', padding: 24 }}>
              <div className="drv-violation-score">0</div>
              <div style={{ fontWeight: 700, marginTop: 4 }}>Không có điểm vi phạm</div>
              <div className="small muted" style={{ marginTop: 4 }}>Hồ sơ hoạt động của bạn tại Cao Lãnh đang đạt chuẩn.</div>
            </div>
          </div>
        </div>
      );
    }

    if (activeSubView === 'help') {
      return (
        <div className="drv-subpage">
          <div className="drv-subpage-header">
            <button type="button" className="drv-back-btn" onClick={() => setActiveSubView(null)}>←</button>
            <h3>Trung tâm Trợ giúp</h3>
          </div>
          <div className="drv-subpage-body stack">
            <div className="drv-info-card">
              <strong>Tổng đài Tài xế Cao Lãnh (24/7)</strong>
              <div className="small muted" style={{ marginTop: 4 }}>Hỗ trợ sự cố đơn hàng, giao nhận COD và xác nhận mã 6 số:</div>
              <a className="btn btn-primary btn-sm" style={{ marginTop: 10 }} href="tel:19001234"><Icon.Phone size={14} /> Gọi 1900 1234</a>
            </div>
            <div className="drv-info-card">
              <strong>Văn phòng đại diện TP. Cao Lãnh</strong>
              <div className="small muted" style={{ marginTop: 4 }}>Đường 30/4, Phường 1, TP. Cao Lãnh, Đồng Tháp</div>
            </div>
          </div>
        </div>
      );
    }

    if (activeSubView === 'settings') {
      return (
        <div className="drv-subpage">
          <div className="drv-subpage-header">
            <button type="button" className="drv-back-btn" onClick={() => setActiveSubView(null)}>←</button>
            <h3>Cài đặt</h3>
          </div>
          <div className="drv-subpage-body stack">
            <div className="drv-info-card stack" style={{ gap: 6 }}>
              <div className="row-between"><span className="muted">Họ tên</span><strong>{driverName}</strong></div>
              <div className="row-between"><span className="muted">Số điện thoại</span><strong className="mono">{profile?.phone || session?.phone}</strong></div>
              <div className="row-between"><span className="muted">Phương tiện</span><strong>{profile?.vehicleType || 'Xe máy'}</strong></div>
              <div className="row-between"><span className="muted">Biển số xe</span><strong className="mono">{profile?.plateNumber || '66B1-452.18'}</strong></div>
              <div className="row-between"><span className="muted">Giới hạn ghép đơn</span><strong className="text-brand-driver">Tối đa {maxConcurrentOrders} đơn (QT02)</strong></div>
            </div>
            <button type="button" className="btn btn-danger btn-block" onClick={logout}>Đăng xuất tài khoản tài xế</button>
          </div>
        </div>
      );
    }

    return null;
  }

  const statusOnDark = Boolean((isRouteSubPage || activeSubView) && !drawerOpen && !showSplash);

  return (
    <div className="drv-stage">
      <div className="drv-phone-shell" aria-label="Khung điện thoại Tài xế Cao Lãnh">
        <span className="iphone-btn iphone-btn-mute" aria-hidden="true" />
        <span className="iphone-btn iphone-btn-vol-up" aria-hidden="true" />
        <span className="iphone-btn iphone-btn-vol-down" aria-hidden="true" />
        <span className="iphone-btn iphone-btn-power" aria-hidden="true" />

        <div className="drv-phone-screen">
          <div className={`iphone-statusbar ${statusOnDark ? 'on-dark' : ''}`} aria-hidden="true">
            <span className="iphone-time">9:41</span>
            <div className="iphone-dynamic-island"><span className="iphone-camera-lens" /></div>
            <div className="iphone-status-icons">
              <svg width="16" height="11" viewBox="0 0 16 11" fill="currentColor">
                <rect x="0" y="7" width="3" height="4" rx="1" />
                <rect x="4.3" y="5" width="3" height="6" rx="1" />
                <rect x="8.6" y="2.5" width="3" height="8.5" rx="1" />
                <rect x="12.9" y="0" width="3" height="11" rx="1" />
              </svg>
              <svg width="15" height="11" viewBox="0 0 16 12" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round">
                <path d="M1.5 4.2C5.2 0.8 10.8 0.8 14.5 4.2" />
                <path d="M4.2 7C6.4 5 9.6 5 11.8 7" />
                <circle cx="8" cy="10" r="1.2" fill="currentColor" stroke="none" />
              </svg>
              <svg width="24" height="12" viewBox="0 0 26 12" fill="none">
                <rect x="0.75" y="1" width="21.5" height="10" rx="2.6" stroke="currentColor" strokeWidth="1.2" opacity="0.45" />
                <rect x="2.5" y="2.75" width="16.5" height="6.5" rx="1.4" fill="currentColor" />
                <path d="M24 4.2C24.8 4.6 24.8 7.4 24 7.8V4.2Z" fill="currentColor" opacity="0.55" />
              </svg>
            </div>
          </div>

          {showSplash && (
            <button type="button" className="drv-splash" onClick={() => setShowSplash(false)} title="Chạm để vào ngay">
              <div className="drv-splash-center">
                <DriverLogoIcon size={88} />
                <div className="drv-splash-title">
                  <span>Tài xế</span>
                  <span>Cao Lãnh</span>
                </div>
              </div>
              <div className="drv-splash-pill">FoodCaoLanh • Tối đa 2 đơn/lượt</div>
            </button>
          )}

          {drawerOpen && (
            <div
              className="drv-drawer-backdrop"
              role="dialog"
              aria-modal="true"
              aria-label="Menu Tài xế Cao Lãnh"
            >
              <button type="button" className="backdrop-dismiss-btn" aria-label="Đóng menu" onClick={() => setDrawerOpen(false)} />
              <aside className="drv-drawer">
                <div className="drv-drawer-profile">
                  <div className="drv-avatar-lg">
                    <span>{getInitials(driverName)}</span>
                    <span className={`drv-status-dot ${isOnline ? 'online' : 'offline'}`} />
                  </div>
                  <div className="drv-drawer-name">{driverName}</div>
                  <div className="drv-drawer-sub">Tài xế Cao Lãnh • {profile?.plateNumber || '66B1'}</div>
                </div>

                <div className="drv-drawer-menu">
                  <button
                    type="button"
                    className="drv-drawer-item"
                    role="switch"
                    aria-checked={isOnline}
                    onClick={() => toggleOnline()}
                  >
                    <span>Trạng thái hoạt động</span>
                    <span className={`drv-ios-switch ${isOnline ? 'on' : ''}`} aria-hidden="true" />
                  </button>
                  <button type="button" className="drv-drawer-item" onClick={() => openDrawerSubView('destinations')}><span>Điểm đến của tôi</span><span className="drv-chevron">›</span></button>
                  <button type="button" className="drv-drawer-item" onClick={() => openDrawerSubView('notifications')}>
                    <span className="row" style={{ gap: 8 }}>Thông báo{notifs?.unreadCount > 0 && <span className="drv-menu-badge">{notifs.unreadCount}</span>}</span>
                    <span className="drv-chevron">›</span>
                  </button>
                  <button type="button" className="drv-drawer-item" onClick={() => openDrawerRoute('/driver/earnings')}><span>Thu nhập</span><span className="drv-chevron">›</span></button>
                  <button type="button" className="drv-drawer-item" onClick={() => openDrawerSubView('wallet')}><span>Ví</span><span className="drv-chevron">›</span></button>
                  <button type="button" className="drv-drawer-item" onClick={() => openDrawerSubView('tier')}><span>Cấp độ</span><span className="drv-chevron">›</span></button>
                  <button type="button" className="drv-drawer-item" onClick={() => openDrawerSubView('violations')}><span>Điểm vi phạm</span><span className="drv-chevron">›</span></button>
                  <button type="button" className="drv-drawer-item" onClick={() => openDrawerRoute('/driver/history')}><span>Lịch sử đơn hàng</span><span className="drv-chevron">›</span></button>
                  <button type="button" className="drv-drawer-item" onClick={() => openDrawerSubView('help')}><span>Trung tâm Trợ giúp</span><span className="drv-chevron">›</span></button>
                  <button type="button" className="drv-drawer-item" onClick={() => openDrawerSubView('settings')}><span>Cài đặt</span><span className="drv-chevron">›</span></button>
                </div>
              </aside>
            </div>
          )}

          {(isRouteSubPage || activeSubView) ? (
            renderSubViewContent()
          ) : (
            <>
              <header className="drv-header">
                <button type="button" className="drv-header-profile" onClick={() => setDrawerOpen(true)} title="Mở menu Tài xế Cao Lãnh">
                  <div className="drv-avatar-sm">
                    <span>{getInitials(driverName)}</span>
                    <span className={`drv-status-dot ${isOnline ? 'online' : 'offline'}`} />
                  </div>
                  <div style={{ textAlign: 'left' }}>
                    <div className="drv-header-name">{driverName}</div>
                    <div className={`drv-header-status ${isOnline ? 'online' : ''}`}>
                      {isOnline ? `Đang hoạt động • ${activeOrderCount}/${maxConcurrentOrders} đơn` : 'Tạm nghỉ'}
                    </div>
                  </div>
                </button>

                <div className="drv-header-actions">
                  <button type="button" className="drv-icon-chip" title="Chọn vị trí tại Cao Lãnh" onClick={() => openDrawerSubView('destinations')}><Icon.Pin size={13} /> Cao Lãnh</button>
                  <button type="button" className="drv-icon-chip" title="Mở danh mục" aria-label="Mở danh mục" onClick={() => setDrawerOpen(true)}><Icon.Menu size={14} /></button>
                </div>
              </header>

              <nav className="drv-tabs">
                <button type="button" className={`drv-tab ${activeTab === 'freepick' ? 'active' : ''}`} onClick={() => navigate('/driver/home')}>
                  FREE-PICK
                  {isOnline && available.length > 0 && <span className="drv-tab-count">{available.length}</span>}
                </button>
                <button type="button" className={`drv-tab ${activeTab === 'active' ? 'active' : ''}`} onClick={() => navigate('/driver/active')}>
                  ĐANG LÀM
                  <span className="drv-tab-count">{activeOrderCount}/{maxConcurrentOrders}</span>
                </button>
              </nav>

              {activeTab === 'freepick' ? (
                <div className="drv-map-area">
                  <iframe
                    title="Bản đồ Google Maps Cao Lãnh"
                    className="drv-gmap-iframe"
                    src={googleMapUrl}
                    loading="lazy"
                    referrerPolicy="no-referrer-when-downgrade"
                    allowFullScreen
                  />

                  {activeOrderCount > 0 && (
                    <button type="button" className="drv-map-top-banner" onClick={() => navigate('/driver/active')}>
                      <span className="icon-inline"><Icon.Scooter size={15} /> Đang giữ <strong>{activeOrderCount}/{maxConcurrentOrders}</strong> đơn ({activeOrders.map(x => `#${x.code.slice(-4)}`).join(', ')})</span>
                      <span style={{ fontWeight: 700 }}>Mở ĐANG LÀM →</span>
                    </button>
                  )}

                  {isOnline && (
                    <div className={`drv-orders-sheet ${ordersSheetOpen ? 'open' : 'collapsed'}`}>
                      <button type="button" className="drv-sheet-handle" onClick={() => setOrdersSheetOpen(v => !v)}>
                        <span className="drv-sheet-bar" />
                        <div className="row-between" style={{ width: '100%' }}>
                          <strong className="small text-brand">
                            Đơn Free-Pick ({available.length}) • Đang giữ {activeOrderCount}/{maxConcurrentOrders}
                          </strong>
                          <span className="small muted">{ordersSheetOpen ? 'Thu gọn ▾' : 'Mở rộng ▴'}</span>
                        </div>
                      </button>

                      {ordersSheetOpen && (
                        <div className="drv-sheet-list">
                          {atMaxOrders && (
                            <div className="drv-limit-banner">
                              Đã đạt giới hạn <strong>{maxConcurrentOrders}/{maxConcurrentOrders} đơn cùng lúc (QT02)</strong>. Hoàn tất ít nhất 1 đơn trước khi nhận thêm.
                            </div>
                          )}
                          {available.length === 0 ? (
                            <div className="small muted" style={{ textAlign: 'center', padding: '10px 6px' }}>
                              Đang tìm đơn mới quanh {selectedSpot.name}...
                            </div>
                          ) : available.map(o => (
                            <div key={o.id} className="drv-order-mini">
                              <div style={{ flex: 1, minWidth: 0 }}>
                                <div className="row" style={{ gap: 6 }}>
                                  <strong className="mono" style={{ fontSize: 13 }}>#{o.code.slice(-4)}</strong>
                                  <span className="badge badge-brand">Ship {formatMoney(o.shippingFee)}</span>
                                  <span className="badge badge-neutral">{PAYMENT_METHOD_VI[o.paymentMethod] || o.paymentMethod}</span>
                                </div>
                                <div className="small" style={{ marginTop: 3, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                                  <span className="dot-pickup">●</span> <strong>{o.restaurantName}</strong> ({o.pickupDistanceKm} km)
                                </div>
                                <div className="small muted" style={{ whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                                  <span className="dot-dropoff">●</span> {o.deliveryAddressText}
                                </div>
                              </div>
                              <button
                                type="button"
                                className={`btn btn-sm btn-pill ${atMaxOrders ? 'btn-warn-outline' : 'btn-primary'}`}
                                onClick={() => acceptOrder(o.id)}
                                title={atMaxOrders ? 'Đã đạt giới hạn 2/2 đơn cùng lúc (QT02)' : 'Nhận giao đơn này'}
                              >
                                {atMaxOrders ? 'Đủ 2/2' : 'Nhận đơn'}
                              </button>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>
                  )}
                </div>
              ) : (
                <div className="drv-active-tab-body">
                  <ActiveOrderScreen onDriverChanged={loadDriverData} />
                </div>
              )}

              {!isOnline && (
                <div className="drv-bottom-bar">
                  <div
                    ref={sliderTrackRef}
                    className="drv-ready-slider"
                    onMouseDown={handleSlideStart}
                    onTouchStart={handleSlideStart}
                    role="button"
                    tabIndex={0}
                    onKeyDown={e => { if (e.key === 'Enter' || e.key === ' ') toggleOnline(); }}
                  >
                    <div
                      className="drv-ready-knob"
                      style={{ transform: isSliding ? `translateX(${slideProgress * 220}px)` : 'translateX(0px)' }}
                    >›</div>
                    <span className="drv-ready-label">Sẵn sàng hoạt động</span>
                  </div>
                </div>
              )}
            </>
          )}
          <div className="iphone-home-indicator" aria-hidden="true" />
        </div>
      </div>
    </div>
  );
}
