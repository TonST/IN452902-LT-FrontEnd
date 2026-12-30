import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, formatTime, ORDER_STATUS_VI, PAYMENT_METHOD_VI } from '../../api/client';
import { useApp } from '../../context/AppContext';
import { Icon } from '../../components/Icons';
import { deliveryPinSchema, validateOrMessage } from '../../shared/validation/schemas';

/**
 * Màn hình Đơn đang làm của Shipper:
 * - Hỗ trợ đồng thời tối đa 2 đơn hàng (QT02 - ĐT18) với tab chuyển đơn
 * - Xác thực QR bàn giao có chữ ký số HMAC-SHA256 tại quán (Chương 5)
 * - Nhập mã xác nhận 6 số do khách hàng đọc + xác nhận COD khi chốt Đã giao (QT03 + QT06)
 */
export default function ActiveOrderScreen({ onDriverChanged }) {
  const { navigate, toast, openModal } = useApp();
  const [activeOrders, setActiveOrders] = useState([]);
  const [selectedId, setSelectedId] = useState('');
  const [codChecked, setCodChecked] = useState(false);
  const [deliveryCode, setDeliveryCode] = useState('');
  const [qrInput, setQrInput] = useState('');
  const [payMerchantMode, setPayMerchantMode] = useState('cash');
  const [submitting, setSubmitting] = useState(false);

  const load = useCallback(async () => {
    try {
      const me = await api('/api/driver/me');
      const list = me.activeOrders || (me.activeOrder ? [me.activeOrder] : []);
      setActiveOrders(list);
      setSelectedId(prev => (prev && list.some(o => o.id === prev)) ? prev : (list[0]?.id || ''));
    } catch (e) { toast(e.message, 'error'); }
  }, [toast]);

  useEffect(() => { load(); }, [load]);

  const active = activeOrders.find(o => o.id === selectedId) || activeOrders[0] || null;

  useEffect(() => {
    if (active) {
      setPayMerchantMode(active.paymentMethod === 'COD' ? 'cash' : 'wallet');
      setDeliveryCode('');
      setCodChecked(false);
      setQrInput('');
    }
  }, [active?.id]);

  async function advance(status) {
    if (!active) return;
    setSubmitting(true);
    try {
      await api(`/api/orders/${active.id}/status`, {
        method: 'PATCH',
        body: { status }
      });
      toast(`Đơn ${active.code}: ${ORDER_STATUS_VI[status]}`);
      await load();
      onDriverChanged?.();
    } catch (e) {
      toast(e.message, 'error');
    } finally {
      setSubmitting(false);
    }
  }

  async function verifyPickupQr(e) {
    e.preventDefault();
    if (!active || !qrInput.trim()) {
      toast('Vui lòng dán chuỗi QR ký số của quán.', 'warn');
      return;
    }
    setSubmitting(true);
    try {
      const res = await api(`/api/orders/${active.id}/verify-qr`, {
        method: 'POST',
        body: { signedPayload: qrInput.trim() }
      });
      toast(res.message || 'Xác thực QR bàn giao thành công!');
      setQrInput('');
      await load();
      onDriverChanged?.();
    } catch (err) {
      toast(err.message, 'error');
    } finally {
      setSubmitting(false);
    }
  }

  async function confirmDeliveryWithPin(e) {
    e.preventDefault();
    if (!active) return;

    const pinCheck = validateOrMessage(deliveryPinSchema, deliveryCode);
    if (!pinCheck.ok) {
      toast(pinCheck.error, 'error');
      return;
    }

    setSubmitting(true);
    try {
      await api(`/api/orders/${active.id}/confirm-delivery`, {
        method: 'POST',
        body: {
          deliveryCode: pinCheck.data,
          codCollected: active.paymentMethod === 'COD' ? codChecked : null
        }
      });
      toast(`Xác thực mã 6 số thành công! Đơn ${active.code} đã hoàn tất giao hàng.`);
      setDeliveryCode('');
      setCodChecked(false);
      await load();
      onDriverChanged?.();
      if (activeOrders.length <= 1) navigate('/driver/earnings');
    } catch (err) {
      toast(err.message, 'error');
      await load();
    } finally {
      setSubmitting(false);
    }
  }

  function cancelOrder() {
    if (!active) return;
    openModal({
      title: `Hủy nhận đơn #${active.code}`,
      message: 'Đơn hàng sẽ được trả về danh sách Chờ tài xế và ghi nhật ký lý do.',
      withInput: true,
      required: true,
      inputLabel: 'Lý do chính đáng',
      defaultValue: 'Xe gặp sự cố giữa đường',
      confirmLabel: 'Trả đơn',
      danger: true,
      onConfirm: async (reason) => {
        try {
          await api(`/api/driver/orders/${active.id}/cancel`, { method: 'POST', body: { reason } });
          toast('Đã trả đơn về danh sách Chờ tài xế.');
          await load();
          onDriverChanged?.();
          if (activeOrders.length <= 1) navigate('/driver/home');
        } catch (e) { toast(e.message, 'error'); }
      }
    });
  }

  if (!active) {
    return (
      <section className="panel">
        <div className="empty">
          Bạn hiện chưa giữ đơn giao nào (0/2 đơn).
          <div style={{ marginTop: 10 }}>
            <button className="btn btn-primary btn-sm" onClick={() => navigate('/driver/home')}>← Về tab FREE-PICK nhận đơn</button>
          </div>
        </div>
      </section>
    );
  }

  const items = active.items || [];
  const subtotal = active.subtotal ?? items.reduce((s, i) => s + (i.lineTotal ?? (i.unitPrice || 0) * (i.quantity || 1)), 0);
  const serviceFee = Math.round(subtotal * 0.15);
  const payToMerchant = Math.max(0, subtotal - serviceFee);
  const customerTotal = active.total ?? Math.max(0, subtotal + (active.shippingFee || 0) - (active.discount || 0));
  const collectCashFromCustomer = active.paymentMethod === 'COD' ? customerTotal : 0;
  const driverReceive = active.shippingFee || 0;
  const payByWallet = active.paymentMethod !== 'COD' || payMerchantMode === 'wallet';

  return (
    <div className="stack" style={{ gap: 10 }}>
      {/* QT02: Thanh chuyển đổi giữa tối đa 2 đơn hàng đang giao đồng thời */}
      <div className="drv-multi-bar">
        <div className="row-between" style={{ marginBottom: 6 }}>
          <span className="small text-brand" style={{ fontWeight: 700 }}>
            Đơn đang giữ: {activeOrders.length}/2 (QT02)
          </span>
          {activeOrders.length < 2 && (
            <button type="button" className="btn btn-sm" onClick={() => navigate('/driver/home')}>+ Nhận thêm đơn 2</button>
          )}
        </div>
        <div className="drv-order-pills">
          {activeOrders.map((o, idx) => (
            <button
              key={o.id}
              type="button"
              className={`drv-order-pill ${o.id === active.id ? 'active' : ''}`}
              onClick={() => setSelectedId(o.id)}
            >
              <span>Đơn {idx + 1}: <strong className="mono">#{o.code.slice(-4)}</strong></span>
              <span className="small" style={{ opacity: 0.85 }}>{ORDER_STATUS_VI[o.status]}</span>
            </button>
          ))}
        </div>
      </div>

      <div className="drv-bill-card">
        <div className="row-between">
          <div className="row" style={{ gap: 6 }}>
            <strong className="mono" style={{ fontSize: 14.5 }}>#{active.code}</strong>
            <span className={`badge ${active.paymentMethod === 'COD' ? 'badge-warn' : 'badge-blue'}`}>{PAYMENT_METHOD_VI[active.paymentMethod] || active.paymentMethod}</span>
          </div>
          <span className="badge badge-brand">{ORDER_STATUS_VI[active.status]}</span>
        </div>
      </div>

      {/* 1. Thông tin quán */}
      <div className="drv-bill-card">
        <div className="drv-bill-title"><span className="icon-inline"><Icon.Store size={14} /> Thông tin quán (Lấy hàng)</span></div>
        <div className="drv-kv"><span className="drv-kv-label">Tên quán</span><span className="drv-kv-val">{active.restaurantName}</span></div>
        <div className="drv-kv"><span className="drv-kv-label">Địa chỉ quán</span><span className="drv-kv-val">{active.restaurantAddress}</span></div>
        <div className="drv-kv"><span className="drv-kv-label">SĐT quán</span><span className="drv-kv-val mono">{active.restaurantPhone || 'Chưa cập nhật'}</span></div>
        {active.restaurantPhone && <a className="btn btn-sm btn-block" href={`tel:${active.restaurantPhone}`}><Icon.Phone size={14} /> Gọi quán ({active.restaurantPhone})</a>}
      </div>

      {/* Xác thực QR bàn giao có chữ ký số tại quán */}
      {(active.status === 'DriverAccepted' || active.status === 'ArrivedAtRestaurant' || active.pickupQrVerifiedAt) && (
        <div className="drv-bill-card">
          <div className="drv-bill-title">
            <span className="icon-inline"><Icon.Lock size={14} /> QR bàn giao tại quán (HMAC-SHA256)</span>
            {active.pickupQrVerifiedAt && <span className="badge badge-brand">✓ Đã quét</span>}
          </div>
          {active.pickupQrVerifiedAt ? (
            <div className="small text-brand" style={{ fontWeight: 600 }}>
              Đã xác thực QR bàn giao thành công lúc {formatTime(active.pickupQrVerifiedAt)}.
            </div>
          ) : (
            <form onSubmit={verifyPickupQr} className="stack" style={{ gap: 6 }}>
              <div className="small muted">Dán chuỗi QR bàn giao 15 phút do Chủ quán tạo để xác thực lấy đúng đơn:</div>
              <input
                className="mono"
                style={{ width: '100%', padding: '7px 9px', border: '1px solid var(--border)', borderRadius: 8, fontSize: 12 }}
                value={qrInput}
                onChange={e => setQrInput(e.target.value)}
                placeholder="eyJPcmRlcklkIjoi...HMAC..."
              />
              <button type="submit" className="btn btn-sm btn-block" disabled={submitting}>Xác thực QR bàn giao</button>
            </form>
          )}
        </div>
      )}

      {/* 2. Thông tin khách hàng */}
      <div className="drv-bill-card">
        <div className="drv-bill-title">
          <span className="icon-inline"><Icon.User size={14} /> Thông tin khách hàng</span>
          {active.distanceKm != null && <span className="mono">{active.distanceKm} km</span>}
        </div>
        <div className="drv-kv"><span className="drv-kv-label">Khách hàng</span><span className="drv-kv-val">{active.customerName}</span></div>
        <div className="drv-kv"><span className="drv-kv-label">SĐT khách</span><span className="drv-kv-val mono">{active.customerPhone}</span></div>
        <div className="drv-kv"><span className="drv-kv-label">Địa chỉ giao</span><span className="drv-kv-val">{active.deliveryAddressText}</span></div>
        {active.note && <div className="drv-kv"><span className="drv-kv-label">Ghi chú</span><span className="drv-kv-val text-warn">{active.note}</span></div>}
        <a className="btn btn-primary btn-sm btn-block" href={`tel:${active.customerPhone}`}><Icon.Phone size={14} /> Gọi khách ({active.customerPhone})</a>
      </div>

      {/* 3. Chi tiết món & Hóa đơn tóm tắt */}
      <div className="drv-bill-card">
        <div className="drv-bill-title">
          <span className="icon-inline"><Icon.Receipt size={14} /> Chi tiết đơn ({items.reduce((s, i) => s + (i.quantity || 1), 0)} món)</span>
        </div>
        <table className="drv-items-table">
          <tbody>
            {items.map((i, idx) => (
              <tr key={idx}>
                <td><strong>{i.itemName}</strong></td>
                <td style={{ textAlign: 'center', width: 34 }} className="mono">×{i.quantity}</td>
                <td style={{ textAlign: 'right', width: 82 }} className="mono">{formatMoney(i.lineTotal ?? (i.unitPrice || 0) * (i.quantity || 1))}</td>
              </tr>
            ))}
          </tbody>
        </table>
        <div className="drv-kv" style={{ marginTop: 6 }}><span className="drv-kv-label">Trả quán ({payByWallet ? 'Ví TX' : 'Tiền mặt'})</span><span className="drv-kv-val mono">{formatMoney(payToMerchant)}</span></div>
        {active.paymentMethod === 'COD' && (
          <div className="drv-pay-toggle">
            <button type="button" className={`drv-pay-opt icon-inline ${payMerchantMode === 'cash' ? 'active' : ''}`} style={{ justifyContent: 'center' }} onClick={() => setPayMerchantMode('cash')}><Icon.Cash size={14} /> Tiền mặt</button>
            <button type="button" className={`drv-pay-opt icon-inline ${payMerchantMode === 'wallet' ? 'active' : ''}`} style={{ justifyContent: 'center' }} onClick={() => setPayMerchantMode('wallet')}><Icon.Wallet size={14} /> Ví TX</button>
          </div>
        )}
        <div className="drv-bill-total">
          <span>Thu khách</span>
          <span className="mono" style={{ color: collectCashFromCustomer > 0 ? 'var(--danger)' : 'var(--brand)' }}>
            {collectCashFromCustomer > 0 ? formatMoney(collectCashFromCustomer) : '0 đ (Đã TT Ví)'}
          </span>
        </div>
      </div>

      <div className="drv-earn-box">
        <div className="drv-bill-total" style={{ borderTop: 'none', paddingTop: 0 }}>
          <span className="text-brand-strong icon-inline"><Icon.Wallet size={15} /> Thu nhập phí ship chuyến này</span>
          <span className="mono text-brand">+{formatMoney(driverReceive)}</span>
        </div>
      </div>

      {/* Các bước cập nhật chặng giao hàng + QT03 nhập mã 6 số */}
      <div className="stack">
        {active.status === 'DriverAccepted' && (
          <button className="btn btn-primary btn-block" disabled={submitting} onClick={() => advance('ArrivedAtRestaurant')}>1. Đã đến quán lấy món</button>
        )}
        {active.status === 'ArrivedAtRestaurant' && (
          <button className="btn btn-primary btn-block" disabled={submitting} onClick={() => advance('PickedUp')}>2. Đã nhận đồ ăn từ quán</button>
        )}
        {active.status === 'PickedUp' && (
          <button className="btn btn-accent btn-block" disabled={submitting} onClick={() => advance('Delivering')}>3. Bắt đầu giao tới khách</button>
        )}
        {active.status === 'Delivering' && (
          <form onSubmit={confirmDeliveryWithPin} className="drv-pin-confirm-box stack" style={{ gap: 8 }}>
            <div className="row-between">
              <strong className="small text-brand-strong">4. Xác nhận nhận hàng bằng mã 6 số (QT03)</strong>
              <span className="small muted">Sai: {active.deliveryCodeFailedAttempts || 0}/5</span>
            </div>
            <div className="small muted">Hỏi khách hàng mã xác nhận 6 chữ số hiển thị trên ứng dụng khách và nhập vào đây:</div>
            <input
              type="text"
              inputMode="numeric"
              maxLength={6}
              className="mono drv-pin-input"
              placeholder="Nhập 6 chữ số (VD: 193847)"
              value={deliveryCode}
              onChange={e => setDeliveryCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
              required
            />
            {active.paymentMethod === 'COD' && (
              <label className="row drv-cod-label">
                <input type="checkbox" checked={codChecked} onChange={e => setCodChecked(e.target.checked)} />
                <strong className="small">Đã thu đủ {formatMoney(collectCashFromCustomer)} tiền mặt COD từ khách</strong>
              </label>
            )}
            <button type="submit" className="btn btn-primary btn-block" disabled={submitting}>
              {submitting ? 'Đang xác thực mã 6 số...' : 'Xác nhận mã 6 số & Hoàn tất giao'}
            </button>
          </form>
        )}
        <button className="btn btn-danger btn-sm btn-block" onClick={cancelOrder}>Hủy nhận đơn (kèm lý do)</button>
      </div>
    </div>
  );
}
