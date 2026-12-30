import React, { useEffect, useState } from 'react';
import { api, formatMoney } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Thanh toán & Xác nhận đặt đơn (Haversine ship + COD / Ví nội bộ + tự sinh mã 6 số QT03).
 */
export default function CheckoutScreen() {
  const { cart, clearCart, navigate, toast, session } = useApp();
  const [addresses, setAddresses] = useState([]);
  const [addressId, setAddressId] = useState('');
  const [wallet, setWallet] = useState({ balance: 0 });
  const [paymentMethod, setPaymentMethod] = useState('COD');
  const [note, setNote] = useState('');
  const [quote, setQuote] = useState(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (session?.role !== 'Customer') return;
    Promise.all([api('/api/customer/addresses'), api('/api/customer/wallet')])
      .then(([addrs, w]) => {
        setAddresses(addrs);
        if (addrs.length > 0) setAddressId(addrs[0].id);
        setWallet(w);
      })
      .catch(e => toast(e.message, 'error'));
  }, [session, toast]);

  useEffect(() => {
    if (!cart.restaurantId || cart.items.length === 0 || !addressId) return;
    const ctrl = new AbortController();
    api('/api/orders/quote', {
      method: 'POST',
      signal: ctrl.signal,
      body: {
        restaurantId: cart.restaurantId,
        deliveryAddressId: addressId,
        items: cart.items.map(i => ({ menuItemId: i.menuItemId, quantity: i.quantity, note: i.note })),
        couponCode: cart.couponCode?.trim() || null
      }
    })
      .then(setQuote)
      .catch(e => {
        if (e.code !== 'request_canceled') setQuote({ error: e.message });
      });
    return () => ctrl.abort();
  }, [cart, addressId]);

  if (cart.items.length === 0) {
    return (
      <section className="panel">
        <div className="empty">Giỏ hàng trống. <button className="btn btn-primary btn-sm" onClick={() => navigate('/customer/home')}>Quay lại trang chủ</button></div>
      </section>
    );
  }

  async function placeOrder() {
    setSubmitting(true);
    try {
      const created = await api('/api/orders', {
        method: 'POST',
        body: {
          restaurantId: cart.restaurantId,
          deliveryAddressId: addressId,
          items: cart.items.map(i => ({ menuItemId: i.menuItemId, quantity: i.quantity, note: i.note })),
          paymentMethod,
          couponCode: cart.couponCode?.trim() || null,
          note: note.trim() || null
        }
      });
      clearCart();
      toast(`Đặt đơn ${created.code} thành công! Mã xác nhận 6 số của bạn: ${created.deliveryConfirmCode}`);
      navigate(`/customer/tracking/${created.id}`);
    } catch (e) {
      toast(e.message, 'error');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="two-col">
      <section className="panel stack">
        <div className="panel-head">
          <h2>Thanh toán &amp; xác nhận đơn hàng</h2>
          <button className="btn btn-sm" onClick={() => navigate('/customer/cart')}>← Sửa giỏ hàng</button>
        </div>

        <div className="field">
          <label>1. Địa chỉ giao hàng</label>
          <select value={addressId} onChange={e => setAddressId(e.target.value)}>
            {addresses.map(a => <option key={a.id} value={a.id}>{a.label} — {a.addressText}</option>)}
          </select>
          <div className="small"><button type="button" className="btn btn-sm" style={{ marginTop: 6 }} onClick={() => navigate('/customer/account')}>+ Quản lý địa chỉ giao hàng</button></div>
        </div>

        <div className="field">
          <label>2. Phương thức thanh toán</label>
          <select value={paymentMethod} onChange={e => setPaymentMethod(e.target.value)}>
            <option value="COD">Tiền mặt khi nhận hàng (COD)</option>
            <option value="Wallet">Ví nội bộ FoodCaoLanh (Số dư: {formatMoney(wallet.balance)})</option>
          </select>
        </div>

        <div className="field">
          <label>3. Ghi chú cho quán &amp; tài xế</label>
          <textarea rows="2" value={note} onChange={e => setNote(e.target.value)} placeholder="Gọi điện khi tới cổng chính..." />
        </div>

        <div className="note-bar">
          Sau khi đặt đơn, hệ thống tự sinh <strong>mã xác nhận 6 số riêng tư</strong>. Bạn đọc mã này cho tài xế khi đã nhận đủ món ăn.
        </div>
      </section>

      <aside className="panel panel-sticky stack">
        <div className="panel-head"><h3>Tóm tắt đơn — {cart.restaurantName}</h3></div>
        <div className="stack" style={{ gap: 6 }}>
          {cart.items.map(i => (
            <div key={i.menuItemId} className="row-between small">
              <span>{i.name} × {i.quantity}</span>
              <span className="mono">{formatMoney(i.price * i.quantity)}</span>
            </div>
          ))}
        </div>

        {quote && !quote.error ? (
          <div style={{ borderTop: '1px solid var(--border)', paddingTop: 10 }} className="stack">
            <div className="row-between"><span>Tiền món</span><span className="mono">{formatMoney(quote.subtotal)}</span></div>
            <div className="row-between small muted"><span>Phí ship theo khoảng cách ({quote.distanceKm} km • ~{quote.etaMinutes}p)</span><span className="mono">{formatMoney(quote.shippingFee)}</span></div>
            {quote.discount > 0 && <div className="row-between small" style={{ color: 'var(--brand)' }}><span>Giảm giá ({cart.couponCode})</span><span className="mono">−{formatMoney(quote.discount)}</span></div>}
            <div className="row-between" style={{ fontWeight: 800, fontSize: 17 }}>
              <span>Tổng thanh toán</span>
              <span className="mono price" style={{ fontSize: 18 }}>{formatMoney(quote.total)}</span>
            </div>
          </div>
        ) : quote?.error ? (
          <div className="note-bar" style={{ borderLeftColor: 'var(--danger)', color: 'var(--danger)' }}>{quote.error}</div>
        ) : (
          <div className="small muted">Đang tính phí giao hàng theo khoảng cách...</div>
        )}

        <button className="btn btn-accent btn-block" disabled={submitting || !quote || !!quote.error} onClick={placeOrder}>
          {submitting ? 'Đang gửi đơn...' : 'Đặt đơn ngay'}
        </button>
      </aside>
    </div>
  );
}
