import React, { useEffect, useState } from 'react';
import QRCode from 'qrcode';

/**
 * Hiển thị mã QR thật dạng ảnh SVG/DataURL cho QR bàn giao ký số HMAC-SHA256 (Chương 5).
 */
export default function QrCodeSvg({ value, size = 180, label = 'Mã QR bàn giao' }) {
  const [dataUrl, setDataUrl] = useState('');

  useEffect(() => {
    let active = true;
    if (!value) {
      setDataUrl('');
      return undefined;
    }
    const styles = typeof window !== 'undefined' ? getComputedStyle(document.documentElement) : null;
    const darkColor = styles?.getPropertyValue('--ink').trim() || 'rgb(23, 35, 30)';
    const lightColor = styles?.getPropertyValue('--surface').trim() || 'rgb(255, 255, 255)';
    QRCode.toDataURL(value, {
      width: size,
      margin: 2,
      color: { dark: darkColor, light: lightColor }
    })
      .then((url) => { if (active) setDataUrl(url); })
      .catch(() => { if (active) setDataUrl(''); });
    return () => { active = false; };
  }, [value, size]);

  if (!dataUrl) {
    return (
      <div className="qr-svg-placeholder" style={{ width: size, height: size }}>
        Đang tạo QR...
      </div>
    );
  }

  return (
    <img
      src={dataUrl}
      alt={label}
      width={size}
      height={size}
      className="qr-svg-frame"
    />
  );
}
