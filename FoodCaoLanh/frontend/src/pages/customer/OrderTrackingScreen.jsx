import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, formatTime, ORDER_STATUS_VI, PAYMENT_METHOD_VI, PAYMENT_STATUS_VI, ROLE_VI, TIMELINE_STEPS } from '../../api/client';
import { useApp } from '../../context/AppContext';
import { Icon } from '../../components/Icons';

/**
 * Màn hình Theo dõi đơn hàng & Mã xác nhận 6 số khi nhận hàng (QT03 - ĐT18).
 */
export default function OrderTrackingScreen({ orderId }) {
  const { navigate, toast, openModal } = useApp();
  const [order, setOrder] = useState(null);
  const [orders, setOrders] = useState([]);
  const [regenerating, setRegenerating] = useState(false);

  const load = useCallback(async () => {
    try {
      const list = await api('/api/orders/mine');
      setOrders(list || []);
      if (orderId) {
        setOrder(await api(`/api/orders/${orderId}`));
      } else {
        const active = (list || []).find(x => x.status !== 'Delivered' && x.status !== 'Cancelled');
        setOrder(active || list?.[0] || null);
      }
    } catch (e) { toast(e.message, 'error'); }
  }, [orderId, toast]);

  useEffect(() => { load(); }, [load]);
  useEffect(() => {
    const t = setInterval(load, 8000);
    return () => clearInterval(t);
  }, [load]);

  function handleCancel() {
    openModal({
      title: `Hủy đơn hàng ${order.code}`,
      message: 'Đơn hàng thanh toán bằng Ví nội bộ sẽ được hoàn tiền ngay lập tức sau khi hủy.',
      withInput: true,
      inputLabel: 'Lý do hủy đơn',
      defaultValue: 'Đổi ý / đặt nhầm món',
      confirmLabel: 'Xác nhận hủy đơn',
      danger: true,
      onConfirm: async (reason) => {
        try {
          await api(`/api/orders/${order.id}/cancel`, { method: 'POST', body: { reason } });
          toast('Đã hủy đơn hàng thành công.');
          load();
        } catch (e) { toast(e.message, 'error'); }
      }
    });
  }

  async function handleRegeneratePin() {
    setRegenerating(true);
    try {
      const res = await api(`/api/orders/${order.id}/regenerate-delivery-code`, { method: 'POST' });
      toast(`Đã cấp lại mã xác nhận 6 số mới: ${res.deliveryConfirmCode}`);
      load();
    } catch (e) {
      toast(e.message, 'error');
    } finally {
      setRegenerating(false);
    }
  }

  function copyPin() {
    if (!order?.deliveryConfirmCode) return;
    navigator.clipboard?.writeText(order.deliveryConfirmCode);
    toast(`Đã sao chép mã 6 số: ${order.deliveryConfirmCode}`);
  }

  if (!order) {
    return (
      <section className="panel">
        <div className="empty">
          Bạn chưa có đơn hàng nào đang theo dõi.
          <div style={{ marginTop: 10 }}>
            <button className="btn btn-primary btn-sm" onClick={() => navigate('/customer/home')}>Đặt món ngay</button>
          </div>
        </div>
      </section>
    );
  }

  const curIdx = TIMELINE_STEPS.findIndex(s => s.key === (order.status === 'ArrivedAtRestaurant' ? 'DriverAccepted' : order.status));
  const canCancel = order.status === 'Pending' || order.status === 'Confirmed';
  const isFinished = order.status === 'Delivered' || order.status === 'Cancelled';
  const pinDigits = (order.deliveryConfirmCode || '------').split('');
  const isPinLocked = (order.deliveryCodeFailedAttempts || 0) >= (order.deliveryCodeMaxAttempts || 5);

  return (
    <section className="panel stack">
      <div className="panel-head">
        <div>
          <h2>Theo dõi đơn hàng {order.code}</h2>
          <div className="small muted">Cập nhật tự động • Đặt lúc {formatTime(order.createdAt)}</div>
        </div>
        <div className="row">
          {orders.length > 1 && (
            <select
              aria-label="Chọn đơn hàng khác"
              value={order.id}
              onChange={e => navigate(`/customer/tracking/${e.target.value}`)}
              style={{ padding: '6px 10px', borderRadius: 10, border: '1px solid var(--border)', font: 'inherit', fontSize: 12.5 }}
            >
              {orders.map(x => (
                <option key={x.id} value={x.id}>
                  {x.code} — {ORDER_STATUS_VI[x.status] || x.status}
                </option>
              ))}
            </select>
          )}
          <span className={`badge ${order.status === 'Delivered' ? 'badge-brand' : order.status === 'Cancelled' ? 'badge-danger' : 'badge-accent'}`}>
            {ORDER_STATUS_VI[order.status] || order.status}
          </span>
          <button className="btn btn-sm" onClick={load}>Làm mới</button>
        </div>
      </div>

      {/* QT03: Thẻ Mã xác nhận 6 số khách đọc cho shipper khi nhận hàng */}
      {order.status !== 'Cancelled' && order.deliveryConfirmCode && (
        <div className={`pin-hero-card ${order.status === 'Delivered' ? 'confirmed' : isPinLocked ? 'locked' : ''}`}>
          <div className="pin-hero-left">
            <div className="row" style={{ gap: 8 }}>
              <span className="badge badge-brand">Mã xác nhận nhận hàng (6 số)</span>
              {order.deliveryCodeConfirmedAt && (
                <span className="badge badge-brand">✓ Đã xác thực lúc {formatTime(order.deliveryCodeConfirmedAt)}</span>
              )}
              {isPinLocked && !order.deliveryCodeConfirmedAt && (
                <span className="badge badge-danger">Đã khóa do nhập sai 5 lần</span>
              )}
            </div>
            <p className="small muted" style={{ margin: '6px 0 0' }}>
              {order.status === 'Delivered'
                ? 'Shipper đã nhập đúng mã 6 số và hoàn tất bàn giao đơn hàng.'
                : 'Chỉ đọc mã 6 số này cho shipper khi bạn đã trực tiếp nhận đủ đồ ăn. Shipper không nhìn thấy mã trên ứng dụng.'}
            </p>
            {order.deliveryCodeFailedAttempts > 0 && !order.deliveryCodeConfirmedAt && (
              <div className="small" style={{ color: 'var(--danger)', marginTop: 4 }}>
                Số lần shipper nhập sai: {order.deliveryCodeFailedAttempts}/{order.deliveryCodeMaxAttempts || 5}
              </div>
            )}
          </div>

          <div className="pin-hero-right">
            <div className="pin-digits-row" aria-label={`Mã xác nhận ${order.deliveryConfirmCode}`}>
              {pinDigits.map((d, idx) => (
                <span key={idx} className="pin-digit-box mono">{d}</span>
              ))}
            </div>
            <div className="row" style={{ justifyContent: 'flex-end', marginTop: 8 }}>
              <button type="button" className="btn btn-sm" onClick={copyPin}>Sao chép mã</button>
              {!isFinished && (
                <button type="button" className="btn btn-sm" disabled={regenerating} onClick={handleRegeneratePin}>
                  {regenerating ? 'Đang cấp mới...' : 'Đổi mã mới'}
                </button>
              )}
            </div>
          </div>
        </div>
      )}

      {order.status !== 'Cancelled' ? (
        <div className="timeline">
          {TIMELINE_STEPS.map((s, idx) => (
            <div key={s.key} className={`t-step ${idx < curIdx ? 'done' : idx === curIdx ? 'now' : ''}`}>{s.short}</div>
          ))}
        </div>
      ) : (
        <div className="note-bar" style={{ borderLeftColor: 'var(--danger)', color: 'var(--danger)' }}>
          Đơn hàng đã bị hủy. {order.logs[order.logs.length - 1]?.reason || ''}
        </div>
      )}

      <div className="grid-2">
        <div className="order-card">
          <strong>Thông tin quán ăn &amp; giao hàng</strong>
          <div className="small"><strong>Quán:</strong> {order.restaurantName} ({order.restaurantAddress})</div>
          <div className="small"><strong>Giao tới:</strong> {order.deliveryAddressText} ({order.distanceKm} km)</div>
          <div className="small"><strong>Thanh toán:</strong> {PAYMENT_METHOD_VI[order.paymentMethod] || order.paymentMethod} ({PAYMENT_STATUS_VI[order.paymentStatus] || order.paymentStatus})</div>
          {order.pickupQrVerifiedAt && (
            <div className="small text-brand" style={{ fontWeight: 600 }}>
              ✓ Shipper đã quét QR bàn giao có chữ ký tại quán ({formatTime(order.pickupQrVerifiedAt)})
            </div>
          )}
          <div className="row" style={{ marginTop: 6 }}>
            <a className="btn btn-sm" href={`tel:${order.restaurantPhone}`}><Icon.Phone size={14} /> Gọi quán ({order.restaurantPhone})</a>
            {order.driverPhone && <a className="btn btn-primary btn-sm" href={`tel:${order.driverPhone}`}><Icon.Phone size={14} /> Gọi tài xế ({order.driverPhone})</a>}
          </div>
          {order.driverName && (
            <div className="note-bar">Tài xế phụ trách: <strong>{order.driverName}</strong> • Biển số <strong className="mono">{order.driverPlate}</strong></div>
          )}
        </div>

        <div className="order-card">
          <strong>Chi tiết món ăn</strong>
          <table>
            <thead><tr><th>Món</th><th>SL</th><th>Thành tiền</th></tr></thead>
            <tbody>
              {order.items.map(i => (
                <tr key={i.id}>
                  <td>{i.itemName}{i.note ? <div className="small muted">Ghi chú: {i.note}</div> : null}</td>
                  <td className="mono">{i.quantity}</td>
                  <td className="mono">{formatMoney(i.lineTotal)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <div className="small muted">Tạm tính: {formatMoney(order.subtotal)} + Phí ship: {formatMoney(order.shippingFee)}{order.discount > 0 ? ` − Giảm: ${formatMoney(order.discount)}` : ''}</div>
          <div className="row-between">
            <strong>Tổng cộng</strong>
            <strong className="mono price" style={{ fontSize: 17 }}>{formatMoney(order.total)}</strong>
          </div>
        </div>
      </div>

      <div className="row-between">
        <div>
          {canCancel ? (
            <button className="btn btn-danger btn-sm" onClick={handleCancel}>Hủy đơn hàng</button>
          ) : !isFinished ? (
            <span className="small muted">Đơn đang chế biến hoặc đang giao — không thể tự hủy trực tiếp.</span>
          ) : null}
        </div>
        <div>
          {order.status === 'Delivered' && !order.review && (
            <button className="btn btn-primary" onClick={() => navigate(`/customer/review/${order.id}`)}>Đánh giá quán &amp; tài xế</button>
          )}
          {order.review && <span className="badge badge-brand">Đã đánh giá: Quán ★{order.review.restaurantRating} • Tài xế ★{order.review.driverRating}</span>}
        </div>
      </div>

      <div>
        <h3 style={{ margin: '8px 0', fontSize: 14 }}>Nhật ký trạng thái đơn</h3>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Trạng thái</th><th>Người thực hiện</th><th>Lý do</th><th>Thời gian</th></tr></thead>
            <tbody>
              {order.logs.map((l, idx) => (
                <tr key={idx}>
                  <td className="small">{ORDER_STATUS_VI[l.fromStatus] || l.fromStatus} → <strong>{ORDER_STATUS_VI[l.toStatus] || l.toStatus}</strong></td>
                  <td>{ROLE_VI[l.actorRole] || l.actorRole}</td>
                  <td>{l.reason || '—'}</td>
                  <td className="small muted">{formatTime(l.createdAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </section>
  );
}
