export {
  SESSION_KEY,
  SESSION_UPDATED_EVENT,
  getStoredSession,
  saveStoredSession,
  httpClient,
  api
} from '../shared/api/httpClient';
export { ApiError, toApiError } from '../shared/api/apiError';

export const CART_KEY = 'foodcaolanh_cart_v1';

export const DEMO_ACCOUNTS = [
  { key: 'customer', label: 'Khách hàng', phone: '0901000001', role: 'Customer' },
  { key: 'restaurant', label: 'Chủ quán', phone: '0902000001', role: 'Restaurant' },
  { key: 'driver1', label: 'Tài xế 1', phone: '0903000001', role: 'Driver' },
  { key: 'driver2', label: 'Tài xế 2', phone: '0903000002', role: 'Driver' },
  { key: 'admin', label: 'Admin', phone: '0900000001', role: 'Admin' }
];

export const ORDER_STATUS_VI = {
  New: 'Đơn mới',
  Pending: 'Chờ xác nhận',
  Confirmed: 'Đã xác nhận',
  Preparing: 'Đang chuẩn bị',
  WaitingForDriver: 'Chờ tài xế',
  DriverAccepted: 'Tài xế đã nhận',
  ArrivedAtRestaurant: 'Đã đến quán',
  PickedUp: 'Đã lấy hàng',
  Delivering: 'Đang giao',
  Delivered: 'Đã giao',
  Cancelled: 'Đã hủy'
};

export const ROLE_VI = {
  Customer: 'Khách hàng',
  Restaurant: 'Chủ quán',
  Driver: 'Tài xế',
  Admin: 'Quản trị viên',
  System: 'Hệ thống'
};

export const PAYMENT_STATUS_VI = {
  Unpaid: 'Chưa thanh toán',
  Paid: 'Đã thanh toán',
  Refunded: 'Đã hoàn tiền'
};

export const PAYMENT_METHOD_VI = {
  COD: 'Tiền mặt (COD)',
  Wallet: 'Ví nội bộ',
  VNPAY: 'VNPay'
};

export const TIMELINE_STEPS = [
  { key: 'Pending', short: 'Chờ duyệt' },
  { key: 'Confirmed', short: 'Đã nhận' },
  { key: 'Preparing', short: 'Chế biến' },
  { key: 'WaitingForDriver', short: 'Chờ tài xế' },
  { key: 'DriverAccepted', short: 'Tài xế nhận' },
  { key: 'PickedUp', short: 'Lấy hàng' },
  { key: 'Delivering', short: 'Đang giao' },
  { key: 'Delivered', short: 'Đã giao' }
];

export function formatMoney(n) {
  return new Intl.NumberFormat('vi-VN').format(Math.round(Number(n || 0))) + ' đ';
}

export function formatTime(iso) {
  if (!iso) return '—';
  return new Date(iso).toLocaleString('vi-VN', { hour12: false });
}

export function playOrderChime() {
  try {
    const ctx = new (window.AudioContext || window.webkitAudioContext)();
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(880, ctx.currentTime);
    osc.frequency.exponentialRampToValueAtTime(1320, ctx.currentTime + 0.18);
    gain.gain.setValueAtTime(0.12, ctx.currentTime);
    gain.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.35);
    osc.connect(gain);
    gain.connect(ctx.destination);
    osc.start();
    osc.stop(ctx.currentTime + 0.36);
  } catch { /* browser autoplay blocked */ }
}
