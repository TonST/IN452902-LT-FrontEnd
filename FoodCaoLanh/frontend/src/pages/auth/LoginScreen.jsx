import React, { useState } from 'react';
import { api, DEMO_ACCOUNTS } from '../../api/client';
import { useApp } from '../../context/AppContext';
import { loginSchema, strongPasswordSchema, phoneSchema, validateOrMessage } from '../../shared/validation/schemas';

/**
 * Màn hình Đăng nhập & Quên mật khẩu OTP (xác thực Zod + JWT Access/Refresh Rotation).
 */
export default function LoginScreen() {
  const { setSession, navigate, toast, defaultRouteForRole } = useApp();
  const [mode, setMode] = useState('login'); // 'login' | 'otp'
  const [phone, setPhone] = useState('0901000001');
  const [password, setPassword] = useState('FoodCL#123');
  const [otpPhone, setOtpPhone] = useState('0901000001');
  const [otpCode, setOtpCode] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [otpHint, setOtpHint] = useState('');
  const [submitting, setSubmitting] = useState(false);

  async function handleLogin(e) {
    e.preventDefault();
    const check = validateOrMessage(loginSchema, { phone, password });
    if (!check.ok) { toast(check.error, 'error'); return; }

    setSubmitting(true);
    try {
      const res = await api('/api/auth/login', {
        method: 'POST',
        body: check.data,
        token: ''
      });
      setSession(res);
      toast(`Xin chào ${res.fullName}!`);
      navigate(defaultRouteForRole(res.role));
    } catch (err) {
      toast(err.message, 'error');
    } finally {
      setSubmitting(false);
    }
  }

  async function handleRequestOtp() {
    const check = validateOrMessage(phoneSchema, otpPhone);
    if (!check.ok) { toast(check.error, 'error'); return; }
    try {
      const res = await api('/api/auth/forgot-password', { method: 'POST', body: { phone: check.data }, token: '' });
      setOtpHint(`Mã OTP đặt lại mật khẩu: ${res.demoOtp}`);
      setOtpCode(res.demoOtp);
      toast(`Đã tạo mã OTP: ${res.demoOtp}`);
    } catch (err) {
      toast(err.message, 'error');
    }
  }

  async function handleReset(e) {
    e.preventDefault();
    const passCheck = validateOrMessage(strongPasswordSchema, newPassword);
    if (!passCheck.ok) { toast(passCheck.error, 'error'); return; }
    try {
      await api('/api/auth/reset-password', {
        method: 'POST',
        body: { phone: otpPhone, otpCode, newPassword },
        token: ''
      });
      toast('Đặt lại mật khẩu thành công! Vui lòng đăng nhập lại.');
      setMode('login');
      setPhone(otpPhone);
      setPassword(newPassword);
    } catch (err) {
      toast(err.message, 'error');
    }
  }

  return (
    <div style={{ maxWidth: 460, margin: '24px auto' }}>
      <section className="panel">
        <div className="panel-head">
          <h2>{mode === 'login' ? 'Đăng nhập FoodCaoLanh' : 'Đặt lại mật khẩu bằng OTP'}</h2>
        </div>

        <div className="tabs" style={{ marginBottom: 14 }}>
          <button className={`tab-btn ${mode === 'login' ? 'active' : ''}`} onClick={() => setMode('login')}>Đăng nhập</button>
          <button className={`tab-btn ${mode === 'otp' ? 'active' : ''}`} onClick={() => setMode('otp')}>Quên mật khẩu</button>
          <button className="tab-btn" onClick={() => navigate('/auth/register')}>Đăng ký mới</button>
        </div>

        {mode === 'login' ? (
          <form onSubmit={handleLogin} className="stack">
            <div className="field">
              <label>Số điện thoại</label>
              <input value={phone} onChange={e => setPhone(e.target.value)} required placeholder="0901000001" />
            </div>
            <div className="field">
              <label>Mật khẩu</label>
              <input type="password" value={password} onChange={e => setPassword(e.target.value)} required />
            </div>
            <button type="submit" className="btn btn-primary btn-block" disabled={submitting}>
              {submitting ? 'Đang xác thực Argon2id...' : 'Đăng nhập'}
            </button>

            <div className="note-bar">
              <strong>Chọn nhanh tài khoản demo (MK: FoodCL#123):</strong>
              <div className="row" style={{ marginTop: 6 }}>
                {DEMO_ACCOUNTS.map(a => (
                  <button key={a.key} type="button" className="btn btn-sm" onClick={() => { setPhone(a.phone); setPassword('FoodCL#123'); }}>
                    {a.label} ({a.phone})
                  </button>
                ))}
              </div>
            </div>
          </form>
        ) : (
          <form onSubmit={handleReset} className="stack">
            <div className="row">
              <div className="field" style={{ flex: 1 }}>
                <label>Số điện thoại đã đăng ký</label>
                <input value={otpPhone} onChange={e => setOtpPhone(e.target.value)} required />
              </div>
              <button type="button" className="btn btn-sm" style={{ marginTop: 18 }} onClick={handleRequestOtp}>Lấy OTP</button>
            </div>
            {otpHint && <div className="note-bar">{otpHint}</div>}
            <div className="field">
              <label>Mã OTP (6 chữ số)</label>
              <input value={otpCode} onChange={e => setOtpCode(e.target.value)} required />
            </div>
            <div className="field">
              <label>Mật khẩu mới (≥ 8 ký tự, gồm chữ hoa và số)</label>
              <input type="password" minLength={8} value={newPassword} onChange={e => setNewPassword(e.target.value)} required />
            </div>
            <button type="submit" className="btn btn-primary btn-block">Lưu mật khẩu mới</button>
          </form>
        )}
      </section>
    </div>
  );
}
