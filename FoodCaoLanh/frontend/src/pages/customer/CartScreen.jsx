import React, { useEffect, useState } from 'react';
import { api, formatMoney } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Giỏ hàng & Áp mã giảm giá (đảm bảo QT01: mỗi đơn chỉ gồm món của một quán).
 */
export default function CartScreen() {
  const { cart, setCart, updateCartItem, clearCart, navigate, session } = useApp();
  const [coupons, setCoupons] = useState([]);

  useEffect(() => {
    api('/api/coupons/active').then(setCoupons).catch(() => {});
  }, []);

  const subtotal = cart.items.reduce((s, i) => s + i.price * i.quantity, 0);

  return (
    <section className="panel" style={{ maxWidth: 760, margin: '0 auto' }}>
      <div className="panel-head">
        <div>
          <h2>Giỏ hàng của bạn</h2>
          {cart.restaurantName && (
            <div className="small muted">
              Quán đang chọn: <strong>{cart.restaurantName}</strong> • Mỗi đơn chỉ gồm món của một quán
            </div>
          )}
        </div>
        {cart.items.length > 0 && <button className="btn btn-danger btn-sm" onClick={clearCart}>Xóa giỏ hàng</button>}
      </div>

      {cart.items.length === 0 ? (
        <div className="empty">
          Giỏ hàng của bạn đang trống.
          <div style={{ marginTop: 10 }}>
            <button className="btn btn-primary btn-sm" onClick={() => navigate('/customer/home')}>Khám phá quán ăn</button>
          </div>
        </div>
      ) : (
        <div className="stack">
          {cart.items.map(it => (
            <div key={it.menuItemId} style={{ padding: 12, border: '1px solid var(--border)', borderRadius: 10 }}>
              <div className="row-between">
                <div>
                  <strong>{it.name}</strong>
                  <div className="small mono muted">{formatMoney(it.price)} × {it.quantity} = <strong>{formatMoney(it.price * it.quantity)}</strong></div>
                </div>
                <div className="row">
                  <button className="btn btn-sm" onClick={() => updateCartItem(it.menuItemId, -1)}>−</button>
                  <span className="mono">{it.quantity}</span>
                  <button className="btn btn-sm" onClick={() => updateCartItem(it.menuItemId, +1)}>+</button>
                </div>
              </div>
              <input
                style={{ marginTop: 8, width: '100%', padding: '7px 10px', border: '1px solid var(--border)', borderRadius: 8, font: 'inherit', fontSize: 12.5 }}
                placeholder="Ghi chú riêng cho món này (vd: ít cay, không hành, để nước riêng)..."
                value={it.note || ''}
                onChange={e => updateCartItem(it.menuItemId, null, e.target.value)}
              />
            </div>
          ))}

          <div className="panel" style={{ background: 'var(--surface-soft)' }}>
            <div className="field">
              <label>Mã giảm giá</label>
              <div className="row">
                <input
                  style={{ flex: 1 }}
                  value={cart.couponCode || ''}
                  onChange={e => setCart(prev => ({ ...prev, couponCode: e.target.value.toUpperCase() }))}
                  placeholder="Nhập mã (VD: CAOLANH15K)"
                />
                <select
                  style={{ flex: 1 }}
                  value=""
                  onChange={e => e.target.value && setCart(prev => ({ ...prev, couponCode: e.target.value }))}
                >
                  <option value="">-- Chọn mã đang hiệu lực --</option>
                  {coupons.map(c => (
                    <option key={c.id} value={c.code}>
                      {c.code} — {c.discountType === 'Percent' ? `Giảm ${c.discountValue}%` : `Giảm ${formatMoney(c.discountValue)}`} (đơn ≥ {formatMoney(c.minOrder)})
                    </option>
                  ))}
                </select>
              </div>
            </div>
          </div>

          <div className="row-between" style={{ paddingTop: 8, borderTop: '1px solid var(--border)' }}>
            <div>
              <div className="small muted">Tạm tính (chưa gồm phí giao hàng theo km)</div>
              <strong className="mono price" style={{ fontSize: 19 }}>{formatMoney(subtotal)}</strong>
            </div>
            <div className="row">
              <button className="btn" onClick={() => navigate(`/customer/restaurant/${cart.restaurantId}`)}>+ Chọn thêm món</button>
              <button
                className="btn btn-accent"
                onClick={() => session?.role === 'Customer' ? navigate('/customer/checkout') : navigate('/auth/login')}
              >
                {session?.role === 'Customer' ? 'Chọn địa chỉ & đặt đơn' : 'Đăng nhập để đặt đơn'}
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
