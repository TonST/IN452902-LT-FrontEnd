import React, { useEffect, useState, useCallback } from 'react';
import { api, formatMoney, formatTime, ORDER_STATUS_VI } from '../../api/client';
import { useApp } from '../../context/AppContext';
import QrCodeSvg from '../../shared/components/QrCodeSvg';

/**
 * Màn hình Quản lý đơn hàng của quán: Xác nhận / Từ chối kèm lý do / Chuẩn bị / Sẵn sàng
 * + Tạo mã QR bàn giao có chữ ký số HMAC-SHA256 (hiệu lực 15 phút) cho shipper quét tại quán.
 */
export default function OrdersScreen({ restaurantId }) {
  const { toast, openModal } = useApp();
  const [orders, setOrders] = useState([]);
  const [qrMap, setQrMap] = useState({});

  const load = useCallback(async () => {
    if (!restaurantId) return;
    try { setOrders(await api(`/api/restaurants/me/orders?restaurantId=${restaurantId}`)); }
    catch (e) { toast(e.message, 'error'); }
  }, [restaurantId, toast]);

  useEffect(() => { load(); }, [load]);

  function updateStatus(orderId, status) {
    if (status === 'Cancelled') {
      openModal({
        title: 'Từ chối / Hủy đơn hàng',
        message: 'Theo quy tắc QT05, quán từ chối đơn bắt buộc phải ghi rõ lý do gửi tới khách hàng.',
        withInput: true,
        required: true,
        inputLabel: 'Lý do từ chối đơn',
        defaultValue: 'Quán tạm hết nguyên liệu',
        confirmLabel: 'Xác nhận từ chối',
        danger: true,
        onConfirm: async (reason) => {
          try {
            await api(`/api/orders/${orderId}/status`, { method: 'PATCH', body: { status, reason } });
            toast('Đã hủy đơn hàng và thông báo cho khách.');
            load();
          } catch (e) { toast(e.message, 'error'); }
        }
      });
      return;
    }

    api(`/api/orders/${orderId}/status`, { method: 'PATCH', body: { status } })
      .then(() => {
        toast(`Đã chuyển trạng thái đơn sang ${ORDER_STATUS_VI[status]}`);
        load();
      })
      .catch(e => toast(e.message, 'error'));
  }

  async function generateHandoverQr(orderId) {
    try {
      const qr = await api(`/api/orders/${orderId}/handover-qr`);
      setQrMap(prev => ({ ...prev, [orderId]: qr }));
      toast(`Đã tạo mã QR bàn giao có chữ ký HMAC-SHA256 (hiệu lực 15 phút) cho đơn ${qr.orderCode}`);
    } catch (e) {
      toast(e.message, 'error');
    }
  }

  function copyPayload(payload) {
    navigator.clipboard?.writeText(payload);
    toast('Đã sao chép chuỗi QR ký số để shipper xác thực.');
  }

  return (
    <section className="panel">
      <div className="panel-head">
        <div>
          <h2>Quản lý đơn hàng của quán</h2>
          <div className="small muted">Xử lý quy trình chế biến và xuất mã QR bàn giao có chữ ký số HMAC-SHA256 cho shipper</div>
        </div>
        <button className="btn btn-sm" onClick={load}>Làm mới</button>
      </div>

      {orders.length === 0 ? <div className="empty">Chưa có đơn hàng nào gửi tới quán này.</div> : (
        <div className="stack">
          {orders.map(o => {
            const qr = qrMap[o.id];
            const canIssueQr = ['WaitingForDriver', 'DriverAccepted', 'ArrivedAtRestaurant'].includes(o.status);

            return (
              <article key={o.id} className="order-card">
                <div className="row-between">
                  <div className="row">
                    <strong className="mono">{o.code}</strong>
                    <span className={`badge ${o.status === 'Pending' ? 'badge-accent' : o.status === 'Delivered' ? 'badge-brand' : o.status === 'Cancelled' ? 'badge-danger' : 'badge-warn'}`}>
                      {ORDER_STATUS_VI[o.status] || o.status}
                    </span>
                    {o.pickupQrVerifiedAt && <span className="badge badge-brand">✓ Đã quét QR bàn giao</span>}
                    <span className="small muted">{formatTime(o.createdAt)}</span>
                  </div>
                  <strong className="mono price">{formatMoney(o.total)}</strong>
                </div>
                <div className="small">Khách: <strong>{o.customerName}</strong> ({o.customerPhone}) • Giao: {o.deliveryAddressText}</div>
                {o.driverName && (
                  <div className="small" style={{ color: 'var(--brand)', fontWeight: 600 }}>
                    Shipper nhận đơn: {o.driverName} • Biển số <span className="mono">{o.driverPlate}</span> ({o.driverPhone})
                  </div>
                )}
                <div className="small">{o.items.map(i => `${i.itemName} × ${i.quantity}${i.note ? ` [${i.note}]` : ''}`).join(' • ')}</div>

                <div className="row">
                  {o.status === 'Pending' && (
                    <>
                      <button className="btn btn-primary btn-sm" onClick={() => updateStatus(o.id, 'Confirmed')}>1. Xác nhận đơn</button>
                      <button className="btn btn-danger btn-sm" onClick={() => updateStatus(o.id, 'Cancelled')}>Từ chối (kèm lý do)</button>
                    </>
                  )}
                  {o.status === 'Confirmed' && (
                    <>
                      <button className="btn btn-primary btn-sm" onClick={() => updateStatus(o.id, 'Preparing')}>2. Đang chế biến</button>
                      <button className="btn btn-danger btn-sm" onClick={() => updateStatus(o.id, 'Cancelled')}>Hủy đơn</button>
                    </>
                  )}
                  {o.status === 'Preparing' && (
                    <button className="btn btn-accent btn-sm" onClick={() => updateStatus(o.id, 'WaitingForDriver')}>3. Sẵn sàng giao (Gọi shipper)</button>
                  )}
                  {canIssueQr && (
                    <button className="btn btn-sm" onClick={() => generateHandoverQr(o.id)}>
                      {qr ? 'Cấp lại QR bàn giao' : 'Tạo QR bàn giao (HMAC 15p)'}
                    </button>
                  )}
                </div>

                {qr && (
                  <div className="qr-handover-box">
                    <QrCodeSvg value={qr.signedPayload} size={136} label={`QR bàn giao ${qr.orderCode}`} />
                    <div className="stack" style={{ flex: 1, minWidth: 0, gap: 6 }}>
                      <div className="row">
                        <span className="badge badge-brand">QR ký số HMAC-SHA256</span>
                        <span className="small muted">Hết hạn: {formatTime(qr.expiresAtUtc)}</span>
                      </div>
                      <div className="small muted">Đưa mã QR này cho shipper quét tại quán để xác nhận bàn giao đơn <strong>{qr.orderCode}</strong> (mỗi đơn chỉ quét 1 lần).</div>
                      <div className="mono qr-payload-preview">{qr.signedPayload}</div>
                      <div className="row">
                        <button type="button" className="btn btn-primary btn-sm" onClick={() => copyPayload(qr.signedPayload)}>
                          Sao chép mã QR ký số
                        </button>
                        <button type="button" className="btn btn-sm" onClick={() => setQrMap(prev => { const n = { ...prev }; delete n[o.id]; return n; })}>
                          Ẩn QR
                        </button>
                      </div>
                    </div>
                  </div>
                )}
              </article>
            );
          })}
        </div>
      )}
    </section>
  );
}
