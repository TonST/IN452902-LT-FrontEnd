import React, { useEffect, useState, useCallback } from 'react';
import { api } from '../../api/client';
import { useApp } from '../../context/AppContext';
import { DeliveryIllustration } from '../../components/MiniCharts';

const CATEGORIES = ['Tất cả', 'Phở', 'Cơm', 'Bún', 'Trà sữa', 'Ăn vặt', 'Hủ tiếu', 'Bánh xèo'];

/**
 * Trang chủ khám phá quán ăn Cao Lãnh (lọc danh mục, tìm kiếm, phân trang API + Cache-Aside).
 */
export default function HomeScreen() {
  const { navigate, toast } = useApp();
  const [category, setCategory] = useState('Tất cả');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [paged, setPaged] = useState({ items: [], totalCount: 0, totalPages: 1, page: 1 });
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const qs = new URLSearchParams();
      if (category !== 'Tất cả') qs.set('category', category);
      if (search.trim()) qs.set('search', search.trim());
      qs.set('page', String(page));
      qs.set('pageSize', '6');
      setPaged(await api(`/api/restaurants/paged?${qs}`));
    } catch (e) {
      toast(e.message, 'error');
    } finally {
      setLoading(false);
    }
  }, [category, search, page, toast]);

  useEffect(() => { load(); }, [load]);

  const restaurants = paged.items || [];
  const promoDeals = restaurants.slice(0, 4);

  return (
    <div className="stack">
      <section className="hero-banner">
        <div>
          <h1>Đặc sản Cao Lãnh<br />Giao nóng tận tay</h1>
          <p>Phí giao hàng tính minh bạch theo km, bàn giao an toàn bằng mã xác nhận 6 số và hỗ trợ thanh toán Ví nội bộ.</p>
          <div className="row" style={{ marginTop: 14 }}>
            <button
              className="hero-cta"
              onClick={() => restaurants[0] && navigate(`/customer/restaurant/${restaurants[0].id}`)}
            >
              Đặt món ngay
            </button>
          </div>
        </div>
        <DeliveryIllustration />
      </section>

      {promoDeals.length > 0 && (
        <section className="panel">
          <div className="panel-head">
            <h2>Gợi ý nổi bật hôm nay</h2>
            <span className="small" style={{ color: 'var(--brand)', fontWeight: 700 }}>Mã ưu đãi: CAOLANH15K • GIAM10PT • FREESHIP</span>
          </div>
          <div className="promo-grid">
            {promoDeals.map((r, idx) => (
              <button key={r.id} type="button" className="promo-card" onClick={() => navigate(`/customer/restaurant/${r.id}`)}>
                <img src={r.coverImage} alt={r.name} loading="lazy" />
                {idx === 0 && <span className="promo-tag">-15K</span>}
                {idx === 1 && <span className="promo-tag">-10%</span>}
                <div className="promo-meta">
                  <div style={{ fontWeight: 700, fontSize: 13, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{r.name}</div>
                  <div className="small muted">★ {r.avgRating} • ~{r.etaMinutes} phút</div>
                </div>
              </button>
            ))}
          </div>
        </section>
      )}

      <section className="panel">
        <div className="panel-head">
          <div>
            <h2>Quán ăn tại TP. Cao Lãnh ({paged.totalCount})</h2>
            <div className="small muted">Chọn quán để xem thực đơn — mỗi đơn đặt món từ một quán duy nhất để đảm bảo đồ ăn nóng hổi</div>
          </div>
          <input
            aria-label="Tìm kiếm quán ăn hoặc món ăn"
            style={{ padding: '8px 12px', border: '1px solid var(--border)', borderRadius: 10, minWidth: 240, font: 'inherit' }}
            placeholder="Tìm phở, cơm tấm, bún cá, trà sữa..."
            value={search}
            onChange={e => { setSearch(e.target.value); setPage(1); }}
          />
        </div>

        <div className="row" style={{ marginBottom: 14 }}>
          {CATEGORIES.map(c => (
            <button key={c} className={`pill ${category === c ? 'active' : ''}`} onClick={() => { setCategory(c); setPage(1); }}>{c}</button>
          ))}
        </div>

        {loading ? (
          <div className="empty">Đang tải danh sách quán ăn...</div>
        ) : restaurants.length === 0 ? (
          <div className="empty">
            Không tìm thấy quán ăn nào phù hợp với từ khóa hiện tại.
            <div style={{ marginTop: 8 }}>
              <button className="btn btn-sm" onClick={() => { setCategory('Tất cả'); setSearch(''); setPage(1); }}>Xem tất cả quán</button>
            </div>
          </div>
        ) : (
          <>
            <div className="rest-grid">
              {restaurants.map(r => (
                <button key={r.id} type="button" className="rest-card" onClick={() => navigate(`/customer/restaurant/${r.id}`)}>
                  <img className="rest-cover" src={r.coverImage} alt={r.name} loading="lazy" />
                  <div className="rest-body">
                    <div className="rest-name">{r.name}</div>
                    <div className="small muted">{r.address}</div>
                    <div className="row-between" style={{ marginTop: 'auto', paddingTop: 6 }}>
                      <span className="badge badge-warn">★ {r.avgRating} ({r.reviewCount})</span>
                      <span className="small muted mono">{r.distanceKm} km • ~{r.etaMinutes}p</span>
                    </div>
                  </div>
                </button>
              ))}
            </div>

            {paged.totalPages > 1 && (
              <div className="row-between" style={{ marginTop: 14, paddingTop: 10, borderTop: '1px solid var(--border)' }}>
                <span className="small muted">Trang {paged.page} / {paged.totalPages} ({paged.totalCount} quán)</span>
                <div className="row">
                  <button className="btn btn-sm" disabled={page <= 1} onClick={() => setPage(p => Math.max(1, p - 1))}>← Trang trước</button>
                  <button className="btn btn-sm" disabled={page >= paged.totalPages} onClick={() => setPage(p => p + 1)}>Trang sau →</button>
                </div>
              </div>
            )}
          </>
        )}
      </section>
    </div>
  );
}
