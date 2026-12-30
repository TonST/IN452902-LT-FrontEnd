import React, { useState } from 'react';
import { api, formatMoney } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Quản lý thực đơn: Thêm / Sửa / Xóa / Ẩn tạm món hết hàng (RES-03, RES-04)
 */
export default function MenuScreen({ restaurant, onReload }) {
  const { toast } = useApp();
  const [newCat, setNewCat] = useState('');
  const [editingId, setEditingId] = useState(null);
  const [form, setForm] = useState({ categoryId: '', name: '', description: '', price: '45000', image: '' });

  if (!restaurant) return <div className="panel"><div className="empty">Chưa có thông tin quán.</div></div>;

  async function addCategory(e) {
    e.preventDefault();
    try {
      await api(`/api/restaurants/me/categories?restaurantId=${restaurant.id}`, { method: 'POST', body: { name: newCat } });
      setNewCat('');
      toast('Đã thêm nhóm món mới.');
      onReload();
    } catch (err) { toast(err.message, 'error'); }
  }

  async function saveItem(e) {
    e.preventDefault();
    const catId = form.categoryId || restaurant.categories[0]?.id;
    try {
      if (editingId) {
        await api(`/api/restaurants/me/items/${editingId}`, {
          method: 'PUT',
          body: { ...form, categoryId: catId, price: Number(form.price), isAvailable: true }
        });
        toast('Đã cập nhật món ăn.');
        setEditingId(null);
      } else {
        await api(`/api/restaurants/me/items?restaurantId=${restaurant.id}`, {
          method: 'POST',
          body: { ...form, categoryId: catId, price: Number(form.price), isAvailable: true }
        });
        toast('Đã thêm món mới vào thực đơn.');
      }
      setForm({ categoryId: catId, name: '', description: '', price: '45000', image: '' });
      onReload();
    } catch (err) { toast(err.message, 'error'); }
  }

  function startEdit(m) {
    setEditingId(m.id);
    setForm({ categoryId: m.categoryId, name: m.name, description: m.description, price: String(m.price), image: m.image || '' });
  }

  async function toggleAvail(m) {
    try {
      await api(`/api/restaurants/me/items/${m.id}/availability`, { method: 'PATCH', body: { isAvailable: !m.isAvailable } });
      toast(m.isAvailable ? `Đã ẩn tạm món ${m.name} (RES-04)` : `Đã mở bán lại ${m.name}`);
      onReload();
    } catch (err) { toast(err.message, 'error'); }
  }

  async function deleteItem(id) {
    if (!window.confirm('Xóa món này khỏi thực đơn?')) return;
    try {
      await api(`/api/restaurants/me/items/${id}`, { method: 'DELETE' });
      toast('Đã xóa món.');
      onReload();
    } catch (err) { toast(err.message, 'error'); }
  }

  return (
    <div className="two-col">
      <section className="panel">
        <div className="panel-head"><h2>Thực đơn — {restaurant.name} (RES-03, RES-04)</h2></div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Món ăn</th><th>Giá bán</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
            <tbody>
              {restaurant.menuItems.map(m => (
                <tr key={m.id}>
                  <td><strong>{m.name}</strong><div className="small muted">{m.description}</div></td>
                  <td className="mono">{formatMoney(m.price)}</td>
                  <td><span className={`badge ${m.isAvailable ? 'badge-brand' : 'badge-neutral'}`}>{m.isAvailable ? 'Còn hàng' : 'Tạm ẩn'}</span></td>
                  <td>
                    <div className="row">
                      <button className="btn btn-sm" onClick={() => startEdit(m)}>Sửa</button>
                      <button className="btn btn-sm" onClick={() => toggleAvail(m)}>{m.isAvailable ? 'Ẩn tạm' : 'Mở bán'}</button>
                      <button className="btn btn-danger btn-sm" onClick={() => deleteItem(m.id)}>Xóa</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <div className="stack">
        <section className="panel">
          <div className="panel-head">
            <h3>{editingId ? 'Sửa món ăn' : 'Thêm món ăn mới (RES-03)'}</h3>
            {editingId && <button className="btn btn-sm" onClick={() => { setEditingId(null); setForm({ categoryId: '', name: '', description: '', price: '45000', image: '' }); }}>Hủy sửa</button>}
          </div>
          <form onSubmit={saveItem} className="stack">
            <div className="field">
              <label>Nhóm món</label>
              <select value={form.categoryId || restaurant.categories[0]?.id || ''} onChange={e => setForm({ ...form, categoryId: e.target.value })}>
                {restaurant.categories.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </div>
            <div className="field"><label>Tên món</label><input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} required /></div>
            <div className="field"><label>Mô tả</label><input value={form.description} onChange={e => setForm({ ...form, description: e.target.value })} /></div>
            <div className="field"><label>Giá bán (VNĐ)</label><input type="number" min="1000" step="1000" value={form.price} onChange={e => setForm({ ...form, price: e.target.value })} required /></div>
            <div className="field"><label>Ảnh món (URL tùy chọn)</label><input value={form.image} onChange={e => setForm({ ...form, image: e.target.value })} /></div>
            <button type="submit" className="btn btn-primary">{editingId ? 'Lưu cập nhật' : '+ Thêm món'}</button>
          </form>
        </section>

        <section className="panel">
          <div className="panel-head"><h3>Thêm nhóm món</h3></div>
          <form onSubmit={addCategory} className="row">
            <input style={{ flex: 1, padding: '8px 10px', border: '1px solid var(--border)', borderRadius: 8, font: 'inherit' }} placeholder="VD: Món ăn kèm, Giải khát..." value={newCat} onChange={e => setNewCat(e.target.value)} required />
            <button type="submit" className="btn btn-primary btn-sm">Thêm</button>
          </form>
        </section>
      </div>
    </div>
  );
}
