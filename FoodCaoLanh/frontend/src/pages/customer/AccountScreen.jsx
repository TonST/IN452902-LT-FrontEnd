import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, formatTime } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Tài khoản, Đổi mật khẩu, Quản lý địa chỉ & Ví nội bộ (AUTH-05, CUS-07, CUS-08)
 */
export default function AccountScreen() {
  const { session, toast } = useApp();
  const [addresses, setAddresses] = useState([]);
  const [wallet, setWallet] = useState({ balance: 0, transactions: [] });
  const [addrForm, setAddrForm] = useState({ label: 'Cơ quan', addressText: '', lat: 10.452, lng: 105.635, isDefault: false });
  const [topUpAmt, setTopUpAmt] = useState('100000');
  const [pwdForm, setPwdForm] = useState({ oldPassword: '', newPassword: '' });

  const load = useCallback(async () => {
    try {
      const [addrs, w] = await Promise.all([api('/api/customer/addresses'), api('/api/customer/wallet')]);
      setAddresses(addrs);
      setWallet(w);
    } catch (e) { toast(e.message, 'error'); }
  }, [toast]);

  useEffect(() => { load(); }, [load]);

  async function addAddress(e) {
    e.preventDefault();
    try {
      await api('/api/customer/addresses', { method: 'POST', body: addrForm });
      setAddrForm({ label: 'Nhà người thân', addressText: '', lat: 10.455, lng: 105.632, isDefault: false });
      toast('Đã thêm địa chỉ giao hàng mới.');
      load();
    } catch (err) { toast(err.message, 'error'); }
  }

  async function topUp(e) {
    e.preventDefault();
    try {
      const w = await api('/api/customer/wallet/topup', { method: 'POST', body: { amount: Number(topUpAmt) } });
      setWallet(w);
      toast(`Đã nạp ${formatMoney(topUpAmt)} vào ví!`);
    } catch (err) { toast(err.message, 'error'); }
  }

  async function changePassword(e) {
    e.preventDefault();
    try {
      await api('/api/auth/change-password', { method: 'POST', body: pwdForm });
      setPwdForm({ oldPassword: '', newPassword: '' });
      toast('Đổi mật khẩu thành công (AUTH-05)!');
    } catch (err) { toast(err.message, 'error'); }
  }

  return (
    <div className="stack">
      <div className="grid-2">
        <section className="panel stack">
          <div className="panel-head"><h3>Sổ địa chỉ giao hàng (CUS-07)</h3></div>
          {addresses.map(a => (
            <div key={a.id} className="row-between" style={{ padding: 10, border: '1px solid var(--border)', borderRadius: 8 }}>
              <div>
                <strong>{a.label}</strong> {a.isDefault && <span className="badge badge-brand">Mặc định</span>}
                <div className="small muted">{a.addressText}</div>
              </div>
              <button className="btn btn-danger btn-sm" onClick={async () => { await api(`/api/customer/addresses/${a.id}`, { method: 'DELETE' }); load(); }}>Xóa</button>
            </div>
          ))}
          <form onSubmit={addAddress} className="stack">
            <div className="grid-2">
              <div className="field"><label>Nhãn</label><input value={addrForm.label} onChange={e => setAddrForm({ ...addrForm, label: e.target.value })} required /></div>
              <div className="field"><label>Địa chỉ tại Cao Lãnh</label><input value={addrForm.addressText} onChange={e => setAddrForm({ ...addrForm, addressText: e.target.value })} required placeholder="Số nhà, tên đường, phường..." /></div>
            </div>
            <label className="row small"><input type="checkbox" checked={addrForm.isDefault} onChange={e => setAddrForm({ ...addrForm, isDefault: e.target.checked })} /> Đặt làm địa chỉ mặc định</label>
            <button type="submit" className="btn btn-primary btn-sm">+ Thêm địa chỉ</button>
          </form>
        </section>

        <section className="panel stack">
          <div className="panel-head">
            <h3>Ví nội bộ FoodCaoLanh (CUS-08)</h3>
            <strong className="mono price" style={{ fontSize: 18 }}>{formatMoney(wallet.balance)}</strong>
          </div>
          <form onSubmit={topUp} className="row">
            <input type="number" min="10000" step="10000" value={topUpAmt} onChange={e => setTopUpAmt(e.target.value)} style={{ padding: '7px 10px', border: '1px solid var(--border)', borderRadius: 8, width: 150, font: 'inherit' }} />
            <button className="btn btn-primary btn-sm" type="submit">Nạp tiền mô phỏng</button>
          </form>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Loại</th><th>Số tiền</th><th>Ghi chú</th><th>Thời gian</th></tr></thead>
              <tbody>
                {wallet.transactions.map(t => (
                  <tr key={t.id}>
                    <td>{t.type}</td>
                    <td className="mono" style={{ color: t.amount >= 0 ? 'var(--brand)' : 'var(--danger)' }}>{t.amount >= 0 ? '+' : ''}{formatMoney(t.amount)}</td>
                    <td>{t.note}</td>
                    <td className="small muted">{formatTime(t.createdAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      </div>

      <section className="panel" style={{ maxWidth: 500 }}>
        <div className="panel-head"><h3>Đổi mật khẩu tài khoản ({session?.phone}) — AUTH-05</h3></div>
        <form onSubmit={changePassword} className="stack">
          <div className="field"><label>Mật khẩu hiện tại</label><input type="password" value={pwdForm.oldPassword} onChange={e => setPwdForm({ ...pwdForm, oldPassword: e.target.value })} required /></div>
          <div className="field"><label>Mật khẩu mới (≥ 6 ký tự)</label><input type="password" minLength={6} value={pwdForm.newPassword} onChange={e => setPwdForm({ ...pwdForm, newPassword: e.target.value })} required /></div>
          <button className="btn btn-primary btn-sm" type="submit">Cập nhật mật khẩu</button>
        </form>
      </section>
    </div>
  );
}
