import React from 'react';
import { api } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Thông tin quán & Bật/tắt nhận đơn (RES-01, RES-02)
 */
export default function RestaurantInfoScreen({ restaurant, onReload }) {
  const { toast } = useApp();
  if (!restaurant) return <div className="panel"><div className="empty">Chưa có thông tin quán.</div></div>;

  async function toggleAccepting() {
    try {
      await api(`/api/restaurants/me/accepting?restaurantId=${restaurant.id}`, {
        method: 'PATCH',
        body: { isAccepting: !restaurant.isAccepting }
      });
      toast(restaurant.isAccepting ? 'Đã tắt trạng thái nhận đơn (quán ẩn khỏi khách — RES-02).' : 'Đã mở nhận đơn trở lại!');
      onReload();
    } catch (e) { toast(e.message, 'error'); }
  }

  async function saveProfile(e) {
    e.preventDefault();
    const fd = new FormData(e.target);
    try {
      await api(`/api/restaurants/me?restaurantId=${restaurant.id}`, {
        method: 'PUT',
        body: {
          name: String(fd.get('name')),
          description: String(fd.get('description')),
          address: String(fd.get('address')),
          coverImage: String(fd.get('coverImage')),
          openTime: String(fd.get('openTime')),
          closeTime: String(fd.get('closeTime'))
        }
      });
      toast('Đã lưu thông tin quán (RES-01).');
      onReload();
    } catch (err) { toast(err.message, 'error'); }
  }

  return (
    <section className="panel" style={{ maxWidth: 680 }}>
      <div className="panel-head">
        <h2>Thông tin quán & Trạng thái nhận đơn (RES-01, RES-02)</h2>
        <button className={`btn btn-sm ${restaurant.isAccepting ? 'btn-primary' : 'btn-danger'}`} onClick={toggleAccepting}>
          {restaurant.isAccepting ? '● Đang nhận đơn' : '○ Đang tạm ngưng'}
        </button>
      </div>

      <form key={restaurant.id} onSubmit={saveProfile} className="stack">
        <div className="field"><label>Tên quán ăn</label><input name="name" defaultValue={restaurant.name} required /></div>
        <div className="field"><label>Mô tả giới thiệu</label><textarea name="description" rows="2" defaultValue={restaurant.description} /></div>
        <div className="field"><label>Địa chỉ quán</label><input name="address" defaultValue={restaurant.address} required /></div>
        <div className="field"><label>Ảnh bìa (URL)</label><input name="coverImage" defaultValue={restaurant.coverImage} /></div>
        <div className="grid-2">
          <div className="field"><label>Giờ mở cửa</label><input name="openTime" defaultValue={restaurant.openTime} /></div>
          <div className="field"><label>Giờ đóng cửa</label><input name="closeTime" defaultValue={restaurant.closeTime} /></div>
        </div>
        <button type="submit" className="btn btn-primary">Lưu cập nhật quán</button>
      </form>
    </section>
  );
}
