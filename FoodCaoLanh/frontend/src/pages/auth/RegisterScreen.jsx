import React, { useState } from 'react';
import { api } from '../../api/client';
import { useApp } from '../../context/AppContext';
import { registerSchema, validateOrMessage } from '../../shared/validation/schemas';

/**
 * Màn hình Đăng ký tài khoản Khách hàng / Chủ quán / Tài xế (xác thực Zod chuẩn bảo mật).
 */
export default function RegisterScreen() {
  const { setSession, navigate, toast, defaultRouteForRole } = useApp();
  const [role, setRole] = useState('Customer');
  const [form, setForm] = useState({
    fullName: '',
    phone: '',
    password: '',
    vehicleType: 'Xe máy',
    plateNumber: '',
    restaurantName: '',
    restaurantAddress: ''
  });
  const [submitting, setSubmitting] = useState(false);

  async function handleSubmit(e) {
    e.preventDefault();
    const check = validateOrMessage(registerSchema, { ...form, role });
    if (!check.ok) {
      toast(check.error, 'error');
      return;
    }

    setSubmitting(true);
    try {
      const res = await api('/api/auth/register', {
        method: 'POST',
        body: check.data,
        token: ''
      });
      toast(res.message, res.accessToken ? 'info' : 'warn');
      if (res.accessToken) {
        setSession(res);
        navigate(defaultRouteForRole(res.role));
      } else {
        navigate('/auth/login');
      }
    } catch (err) {
      toast(err.message, 'error');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div style={{ maxWidth: 500, margin: '24px auto' }}>
      <section className="panel">
        <div className="panel-head">
          <h2>Đăng ký tài khoản mới</h2>
          <button className="btn btn-sm" onClick={() => navigate('/auth/login')}>← Đăng nhập</button>
        </div>

        <form onSubmit={handleSubmit} className="stack">
          <div className="field">
            <label>Vai trò sử dụng</label>
            <select value={role} onChange={e => setRole(e.target.value)}>
              <option value="Customer">Khách hàng (Kích hoạt ngay)</option>
              <option value="Restaurant">Chủ quán ăn (Chờ Quản trị viên duyệt)</option>
              <option value="Driver">Tài xế giao hàng (Chờ Quản trị viên duyệt)</option>
            </select>
          </div>
          <div className="field">
            <label>Họ và tên</label>
            <input value={form.fullName} onChange={e => setForm({ ...form, fullName: e.target.value })} required placeholder="Nguyễn Văn An" />
          </div>
          <div className="field">
            <label>Số điện thoại (9–12 chữ số)</label>
            <input value={form.phone} onChange={e => setForm({ ...form, phone: e.target.value })} required placeholder="0909123456" />
          </div>
          <div className="field">
            <label>Mật khẩu (≥ 8 ký tự, có ít nhất 1 chữ hoa và 1 chữ số)</label>
            <input type="password" minLength={8} value={form.password} onChange={e => setForm({ ...form, password: e.target.value })} required placeholder="VD: CaoLanh#2026" />
          </div>

          {role === 'Driver' && (
            <div className="grid-2">
              <div className="field">
                <label>Loại phương tiện</label>
                <input value={form.vehicleType} onChange={e => setForm({ ...form, vehicleType: e.target.value })} required />
              </div>
              <div className="field">
                <label>Biển số xe</label>
                <input value={form.plateNumber} onChange={e => setForm({ ...form, plateNumber: e.target.value })} required placeholder="66B1-123.45" />
              </div>
            </div>
          )}

          {role === 'Restaurant' && (
            <>
              <div className="field">
                <label>Tên quán ăn</label>
                <input value={form.restaurantName} onChange={e => setForm({ ...form, restaurantName: e.target.value })} required placeholder="Bún Riêu Cua Cô Ba" />
              </div>
              <div className="field">
                <label>Địa chỉ quán tại Cao Lãnh</label>
                <input value={form.restaurantAddress} onChange={e => setForm({ ...form, restaurantAddress: e.target.value })} required placeholder="15 Nguyễn Huệ, P.2, TP. Cao Lãnh" />
              </div>
            </>
          )}

          <button type="submit" className="btn btn-primary btn-block" disabled={submitting}>
            {submitting ? 'Đang tạo tài khoản...' : 'Hoàn tất đăng ký'}
          </button>
        </form>
      </section>
    </div>
  );
}
