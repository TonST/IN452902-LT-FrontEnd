import React, { useState, useEffect } from 'react';

/**
 * Hộp thoại xác nhận / nhập lý do sạch sẽ thay thế window.confirm & window.prompt.
 */
export default function ConfirmModal({ modal, onClose }) {
  const [inputValue, setInputValue] = useState('');

  useEffect(() => {
    setInputValue(modal?.defaultValue || '');
  }, [modal]);

  useEffect(() => {
    if (!modal) return undefined;
    function onKeyDown(e) {
      if (e.key === 'Escape') onClose();
    }
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [modal, onClose]);

  if (!modal) return null;

  function handleConfirm(e) {
    e?.preventDefault();
    if (modal.withInput && modal.required && !inputValue.trim()) return;
    modal.onConfirm?.(modal.withInput ? inputValue.trim() : true);
    onClose();
  }

  return (
    <div
      className="modal-backdrop"
      role="dialog"
      aria-modal="true"
      aria-labelledby="modal-title"
    >
      <button type="button" className="backdrop-dismiss-btn" aria-label="Đóng hộp thoại" onClick={onClose} />
      <div className="modal-card">
        <div className="modal-head">
          <h3 id="modal-title">{modal.title || 'Xác nhận thao tác'}</h3>
          <button type="button" className="btn btn-sm" onClick={onClose} aria-label="Đóng">✕</button>
        </div>
        {modal.message && <p className="small muted" style={{ margin: '0 0 12px' }}>{modal.message}</p>}
        <form onSubmit={handleConfirm} className="stack">
          {modal.withInput && (
            <div className="field">
              {modal.inputLabel && <label>{modal.inputLabel}</label>}
              <input
                autoFocus
                value={inputValue}
                onChange={e => setInputValue(e.target.value)}
                placeholder={modal.placeholder || 'Nhập nội dung...'}
                required={modal.required}
              />
            </div>
          )}
          <div className="row" style={{ justifyContent: 'flex-end', marginTop: 6 }}>
            <button type="button" className="btn btn-sm" onClick={onClose}>Hủy bỏ</button>
            <button type="submit" className={`btn btn-sm ${modal.danger ? 'btn-danger' : 'btn-primary'}`}>
              {modal.confirmLabel || 'Xác nhận'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
