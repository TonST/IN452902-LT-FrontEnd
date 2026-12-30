import React, { useEffect, useState, useCallback } from 'react';
import { api } from '../../api/client';
import { useApp } from '../../context/AppContext';

/**
 * Màn hình Cấu hình bảng phí ship theo khoảng cách km (ADM-04)
 */
export default function ShippingConfigScreen() {
  const { toast } = useApp();
  const [rules, setRules] = useState([]);

  const load = useCallback(async () => {
    try { setRules(await api('/api/admin/shipping-rules')); }
    catch (e) { toast(e.message, 'error'); }
  }, [toast]);

  useEffect(() => { load(); }, [load]);

  function addTier() {
    const last = rules[rules.length - 1];
    setRules([...rules, { minKm: last ? last.maxKm : 0, maxKm: (last ? Number(last.maxKm) : 0) + 5, fee: 30000 }]);
  }

  async function save() {
    try {
      await api('/api/admin/shipping-rules', {
        method: 'PUT',
        body: rules.map(r => ({ minKm: Number(r.minKm), maxKm: Number(r.maxKm), fee: Number(r.fee) }))
      });
      toast('Đã lưu bảng giá phí ship (ADM-04)!');
      load();
    } catch (e) { toast(e.message, 'error'); }
  }

  return (
    <section className="panel" style={{ maxWidth: 720 }}>
      <div className="panel-head">
        <h2>Cấu hình bảng giá phí ship theo km (ADM-04)</h2>
        <div className="row">
          <button className="btn btn-sm" onClick={addTier}>+ Thêm bậc</button>
          <button className="btn btn-primary btn-sm" onClick={save}>Lưu cấu hình</button>
        </div>
      </div>

      <div className="stack">
        {rules.map((r, idx) => (
          <div key={idx} className="grid-4" style={{ alignItems: 'end' }}>
            <div className="field"><label>Từ (km)</label><input type="number" step="0.5" value={r.minKm} onChange={e => setRules(prev => prev.map((x, i) => i === idx ? { ...x, minKm: e.target.value } : x))} /></div>
            <div className="field"><label>Đến (km)</label><input type="number" step="0.5" value={r.maxKm} onChange={e => setRules(prev => prev.map((x, i) => i === idx ? { ...x, maxKm: e.target.value } : x))} /></div>
            <div className="field"><label>Phí ship (VNĐ)</label><input type="number" step="1000" value={r.fee} onChange={e => setRules(prev => prev.map((x, i) => i === idx ? { ...x, fee: e.target.value } : x))} /></div>
            <button className="btn btn-danger btn-sm" onClick={() => setRules(prev => prev.filter((_, i) => i !== idx))}>Xóa bậc</button>
          </div>
        ))}
      </div>
    </section>
  );
}
