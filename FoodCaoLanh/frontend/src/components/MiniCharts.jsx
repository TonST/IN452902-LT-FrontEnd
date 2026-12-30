import React from 'react';

/**
 * Biểu đồ đường vùng xanh ngọc cho Chủ quán (Biểu đồ doanh thu 7 ngày)
 */
export function RevenueAreaChart({ height = 165, points = [38, 52, 66, 56, 82, 74, 88] }) {
  const w = 360;
  const h = height;
  const padL = 34;
  const padR = 14;
  const padT = 16;
  const padB = 24;
  const innerW = w - padL - padR;
  const innerH = h - padT - padB;
  const days = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];

  const coords = points.map((v, i) => ({
    x: padL + (i / (points.length - 1)) * innerW,
    y: padT + innerH - (v / 100) * innerH
  }));

  const lineD = coords.map((p, i) => (i === 0 ? `M ${p.x} ${p.y}` : `L ${p.x} ${p.y}`)).join(' ');
  const areaD = `${lineD} L ${coords[coords.length - 1].x} ${h - padB} L ${coords[0].x} ${h - padB} Z`;

  return (
    <svg viewBox={`0 0 ${w} ${h}`} style={{ width: '100%', height: 'auto', display: 'block' }}>
      <defs>
        <linearGradient id="revGrad" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stopColor="var(--brand-mid)" stopOpacity="0.28" />
          <stop offset="100%" stopColor="var(--brand-mid)" stopOpacity="0.02" />
        </linearGradient>
      </defs>
      {[0, 50, 100].map((v, idx) => {
        const y = padT + innerH - (v / 100) * innerH;
        const lbl = idx === 0 ? '0đ' : idx === 1 ? '5M' : '10M';
        return (
          <g key={v}>
            <line x1={padL} y1={y} x2={w - padR} y2={y} stroke="var(--chart-grid)" strokeDasharray="3 3" />
            <text x={padL - 6} y={y + 3} textAnchor="end" fontSize="10" fill="var(--chart-axis)">{lbl}</text>
          </g>
        );
      })}
      <path d={areaD} fill="url(#revGrad)" />
      <path d={lineD} fill="none" stroke="var(--brand)" strokeWidth="2.5" strokeLinejoin="round" />
      {coords.map((p, i) => (
        <g key={i}>
          <circle cx={p.x} cy={p.y} r="4" fill="var(--surface)" stroke="var(--brand)" strokeWidth="2.2" />
          <text x={p.x} y={h - 6} textAnchor="middle" fontSize="10" fill="var(--muted)">{days[i]}</text>
        </g>
      ))}
    </svg>
  );
}

/**
 * Biểu đồ 2 đường (Doanh thu xanh lá + Đơn hàng xanh dương) cho Admin
 */
export function AdminDualChart({ height = 165 }) {
  const w = 520;
  const h = height;
  const padL = 26;
  const padR = 16;
  const padT = 16;
  const padB = 24;
  const innerW = w - padL - padR;
  const innerH = h - padT - padB;
  const days = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];

  const revPts = [42, 58, 50, 72, 66, 86, 82];
  const ordPts = [26, 40, 34, 48, 46, 60, 58];

  const toCoords = (arr) => arr.map((v, i) => ({
    x: padL + (i / (arr.length - 1)) * innerW,
    y: padT + innerH - (v / 100) * innerH
  }));

  const rC = toCoords(revPts);
  const oC = toCoords(ordPts);
  const pathOf = (c) => c.map((p, i) => (i === 0 ? `M ${p.x} ${p.y}` : `L ${p.x} ${p.y}`)).join(' ');
  const areaR = `${pathOf(rC)} L ${rC[rC.length - 1].x} ${h - padB} L ${rC[0].x} ${h - padB} Z`;

  return (
    <svg viewBox={`0 0 ${w} ${h}`} style={{ width: '100%', height: 'auto', display: 'block' }}>
      <defs>
        <linearGradient id="admGrad" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stopColor="var(--brand-mid)" stopOpacity="0.22" />
          <stop offset="100%" stopColor="var(--blue)" stopOpacity="0.02" />
        </linearGradient>
      </defs>
      {[25, 50, 75].map(v => {
        const y = padT + innerH - (v / 100) * innerH;
        return <line key={v} x1={padL} y1={y} x2={w - padR} y2={y} stroke="var(--chart-grid)" strokeDasharray="3 3" />;
      })}
      <path d={areaR} fill="url(#admGrad)" />
      <path d={pathOf(rC)} fill="none" stroke="var(--brand-driver)" strokeWidth="2.5" />
      <path d={pathOf(oC)} fill="none" stroke="var(--blue)" strokeWidth="2.3" />
      {rC.map((p, i) => (
        <g key={i}>
          <circle cx={p.x} cy={p.y} r="3.6" fill="var(--surface)" stroke="var(--brand-driver)" strokeWidth="2" />
          <circle cx={oC[i].x} cy={oC[i].y} r="3.3" fill="var(--surface)" stroke="var(--blue)" strokeWidth="2" />
          <text x={p.x} y={h - 6} textAnchor="middle" fontSize="10.5" fill="var(--muted)">{days[i]}</text>
        </g>
      ))}
    </svg>
  );
}

/**
 * Minh họa shipper giao hàng vector sắc nét cho Hero Banner Khách hàng
 */
export function DeliveryIllustration({ compact = false }) {
  return (
    <svg viewBox="0 0 240 150" style={{ width: '100%', maxWidth: compact ? 150 : 220, marginLeft: 'auto', display: 'block' }}>
      <circle cx="170" cy="72" r="56" fill="rgba(255,255,255,0.14)" />
      <circle cx="66" cy="52" r="14" fill="rgba(255,255,255,0.18)" />
      <path d="M66 44c-4.4 0-8 3.6-8 8 0 6 8 13 8 13s8-7 8-13c0-4.4-3.6-8-8-8zm0 11a3 3 0 1 1 0-6 3 3 0 0 1 0 6z" fill="var(--surface)" opacity="0.9" />
      {/* Delivery Box */}
      <rect x="64" y="66" width="44" height="36" rx="6" fill="var(--brand-deep)" stroke="var(--brand-soft)" strokeWidth="2" />
      <text x="86" y="88" textAnchor="middle" fill="var(--surface)" fontSize="12" fontWeight="800">CL</text>
      {/* Scooter body */}
      <path d="M72 106 h76 c10 0 18-8 22-22 l-12-20 h-14 l-6 20 h-44 z" fill="var(--surface)" />
      <rect x="136" y="42" width="18" height="22" rx="9" fill="var(--accent-soft)" />
      <path d="M133 46 c0-10 24-10 24 0 z" fill="var(--brand-deep)" />
      {/* Wheels */}
      <circle cx="96" cy="116" r="16" fill="var(--ink)" stroke="var(--surface)" strokeWidth="4" />
      <circle cx="96" cy="116" r="5" fill="var(--border-mint-strong)" />
      <circle cx="176" cy="116" r="16" fill="var(--ink)" stroke="var(--surface)" strokeWidth="4" />
      <circle cx="176" cy="116" r="5" fill="var(--border-mint-strong)" />
      <line x1="36" y1="134" x2="216" y2="134" stroke="rgba(255,255,255,0.35)" strokeWidth="3" strokeLinecap="round" />
    </svg>
  );
}
