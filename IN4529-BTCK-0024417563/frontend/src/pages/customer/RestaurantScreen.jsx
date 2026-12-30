import React, { useEffect, useState } from 'react';
import { api, formatMoney, formatTime } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Trang chi tiết quán & thực đơn theo nhóm món (CUS-03, CUS-04, CUS-05)
 */
export default function RestaurantScreen({ restaurantId }) {
  const { navigate, addToCart, cart, toast } = useApp();
  const [rest, setRest] = useState(null);

  useEffect(() => {
    api(`/api/restaurants/${restaurantId}`)
      .then(setRest)
      .catch(e => toast(e.message, 'error'));
  }, [restaurantId, toast]);

  if (!rest) return <div className="panel"><div className="empty">Đang tải thực đơn quán...</div></div>;

  const cartCount = cart.items.reduce((s, i) => s + i.quantity, 0);

  return (
    <div className="stack">
      <section className="panel">
        <div className="row-between" style={{ marginBottom: 12 }}>
          <button className="btn btn-sm" onClick={() => navigate('/customer/home')}>← Danh sách quán</button>
          <div className="row">
            <span className="badge badge-brand">Giờ mở cửa: {rest.openTime} – {rest.closeTime}</span>
            <button className="btn btn-accent btn-sm" onClick={() => navigate('/customer/cart')}>
              Xem giỏ hàng ({cartCount})
            </button>
          </div>
        </div>

        <div className="row" style={{ alignItems: 'flex-start', marginBottom: 16 }}>
          <img src={rest.coverImage} alt={rest.name} style={{ width: 140, height: 100, borderRadius: 10, objectFit: 'cover' }} />
          <div style={{ flex: 1 }}>
            <h2 style={{ margin: '0 0 4px' }}>{rest.name}</h2>
            <div className="small muted">{rest.address} • <a href={`tel:${rest.ownerPhone}`}>Gọi quán: {rest.ownerPhone}</a></div>
            <div className="row" style={{ marginTop: 6 }}>
              <span className="badge badge-warn">★ {rest.avgRating} ({rest.reviewCount} đánh giá)</span>
            </div>
            <p className="small" style={{ margin: '6px 0 0' }}>{rest.description}</p>
          </div>
        </div>

        {rest.categories.map(cat => (
          <div key={cat.id} style={{ marginTop: 16 }}>
            <h3 style={{ margin: '0 0 8px', fontSize: 15, color: 'var(--brand)' }}>{cat.name}</h3>
            <div className="menu-grid">
              {cat.items.map(it => (
                <div key={it.id} className={`menu-card ${!it.isAvailable ? 'off' : ''}`}>
                  <div>
                    <div style={{ fontWeight: 700 }}>{it.name}</div>
                    <div className="small muted">{it.description}</div>
                  </div>
                  <div className="row-between">
                    <span className="price">{formatMoney(it.price)}</span>
                    <button className="btn btn-primary btn-sm" disabled={!it.isAvailable} onClick={() => addToCart(rest, it)}>
                      {it.isAvailable ? '+ Thêm vào giỏ' : 'Hết hàng'}
                    </button>
                  </div>
                </div>
              ))}
            </div>
          </div>
        ))}
      </section>

      <section className="panel">
        <div className="panel-head"><h3>Đánh giá từ khách hàng ({rest.reviews.length})</h3></div>
        {rest.reviews.length === 0 ? <div className="empty">Quán chưa có đánh giá nào.</div> : rest.reviews.map(rv => (
          <div key={rv.id} style={{ padding: '10px 0', borderBottom: '1px solid var(--border)' }}>
            <div className="row-between">
              <span className="text-star">{'★'.repeat(rv.restaurantRating)}{'☆'.repeat(5 - rv.restaurantRating)}</span>
              <span className="small muted">{formatTime(rv.createdAt)}</span>
            </div>
            <p style={{ margin: '4px 0 0' }}>{rv.comment}</p>
            {rv.restaurantReply && <div className="note-bar" style={{ marginTop: 6 }}><strong>Quán phản hồi:</strong> {rv.restaurantReply}</div>}
          </div>
        ))}
      </section>
    </div>
  );
}
