import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, formatTime } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Quản lý mã giảm giá: Tạo / Sửa / Vô hiệu hóa (ADM-03)
 */
export default function CouponsScreen() {
  const { toast } = useApp();
  const [coupons, setCoupons] = useState([]);
  const [form, setForm] = useState({
    code: '', discountType: 'Fixed', discountValue: '15000', minOrder: '50000',
    expiresAt: new Date(Date.now() + 30 * 86400000).toISOString().slice(0, 16), usageLimit: '100', isActive: true
  });

  const load = useCallback(async () => {
    try { setCoupons(await api('/api/admin/coupons')); }
    catch (e) { toast(e.message, 'error'); }
  }, [toast]);

  useEffect(() => { load(); }, [load]);

  async function createCoupon(e) {
    e.preventDefault();
    try {
      await api('/api/admin/coupons', {
        method: 'POST',
        body: {
          ...form,
          code: form.code.trim().toUpperCase(),
          discountValue: Number(form.discountValue),
          minOrder: Number(form.minOrder),
          usageLimit: Number(form.usageLimit),
          expiresAt: new Date(form.expiresAt).toISOString()
        }
      });
      setForm({ ...form, code: '' });
      toast('Đã phát hành mã giảm giá (ADM-03).');
      load();
    } catch (err) { toast(err.message, 'error'); }
  }

  async function toggleCoupon(c) {
    try {
      await api(`/api/admin/coupons/${c.id}`, {
        method: 'PUT',
        body: {
          code: c.code, discountType: c.discountType, discountValue: c.discountValue,
          minOrder: c.minOrder, expiresAt: c.expiresAt, usageLimit: c.usageLimit, isActive: !c.isActive
        }
      });
      toast(`Mã ${c.code} → ${c.isActive ? 'Đã vô hiệu hóa' : 'Đã kích hoạt'}`);
      load();
    } catch (e) { toast(e.message, 'error'); }
  }

  return (
    <div className="grid-2">
      <section className="panel">
        <div className="panel-head"><h2>Tạo mã giảm giá mới (ADM-03)</h2></div>
        <form onSubmit={createCoupon} className="stack">
          <div className="field"><label>Mã Coupon</label><input value={form.code} onChange={e => setForm({ ...form, code: e.target.value.toUpperCase() })} required placeholder="SENHONG20K" /></div>
          <div className="grid-2">
            <div className="field">
              <label>Loại giảm</label>
              <select value={form.discountType} onChange={e => setForm({ ...form, discountType: e.target.value })}>
                <option value="Fixed">Tiền cố định (VNĐ)</option>
                <option value="Percent">Phần trăm (%)</option>
              </select>
            </div>
            <div className="field"><label>Giá trị giảm</label><input type="number" min="1" value={form.discountValue} onChange={e => setForm({ ...form, discountValue: e.target.value })} required /></div>
          </div>
          <div className="grid-2">
            <div className="field"><label>Đơn tối thiểu (VNĐ)</label><input type="number" min="0" value={form.minOrder} onChange={e => setForm({ ...form, minOrder: e.target.value })} required /></div>
            <div className="field"><label>Giới hạn lượt dùng</label><input type="number" min="1" value={form.usageLimit} onChange={e => setForm({ ...form, usageLimit: e.target.value })} required /></div>
          </div>
          <div className="field"><label>Hạn sử dụng</label><input type="datetime-local" value={form.expiresAt} onChange={e => setForm({ ...form, expiresAt: e.target.value })} required /></div>
          <button type="submit" className="btn btn-primary">Phát hành mã</button>
        </form>
      </section>

      <section className="panel">
        <div className="panel-head"><h2>Danh sách mã giảm giá ({coupons.length})</h2></div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Mã</th><th>Giảm</th><th>Lượt dùng</th><th>Hết hạn</th><th></th></tr></thead>
            <tbody>
              {coupons.map(c => (
                <tr key={c.id}>
                  <td className="mono"><strong>{c.code}</strong></td>
                  <td className="mono">{c.discountType === 'Percent' ? `${c.discountValue}%` : formatMoney(c.discountValue)}</td>
                  <td className="mono">{c.usedCount}/{c.usageLimit}</td>
                  <td className="small muted">{formatTime(c.expiresAt)}</td>
                  <td><button className="btn btn-sm" onClick={() => toggleCoupon(c)}>{c.isActive ? 'Tắt' : 'Bật'}</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
