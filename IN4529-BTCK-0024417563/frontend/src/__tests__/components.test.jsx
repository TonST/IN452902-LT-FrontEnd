import React from 'react';
import { describe, it, expect, vi } from 'vitest';
import { render, screen, fireEvent } from '@testing-library/react';
import ConfirmModal from '../shared/components/ConfirmModal';
import { formatMoney, ORDER_STATUS_VI } from '../api/client';

describe('UI components and format helpers', () => {
  it('formats Vietnamese Dong currency cleanly', () => {
    expect(formatMoney(48000)).toContain('48');
    expect(formatMoney(48000)).toContain('đ');
    expect(ORDER_STATUS_VI.WaitingForDriver).toBe('Chờ tài xế');
  });

  it('renders ConfirmModal and returns user input on confirm', () => {
    const onConfirm = vi.fn();
    const onClose = vi.fn();
    render(
      <ConfirmModal
        modal={{
          title: 'Hủy đơn hàng',
          message: 'Nhập lý do hủy đơn',
          withInput: true,
          required: true,
          defaultValue: 'Hết món',
          confirmLabel: 'Xác nhận hủy',
          onConfirm
        }}
        onClose={onClose}
      />
    );

    expect(screen.getByText('Hủy đơn hàng')).toBeInTheDocument();
    fireEvent.click(screen.getByText('Xác nhận hủy'));
    expect(onConfirm).toHaveBeenCalledWith('Hết món');
    expect(onClose).toHaveBeenCalled();
  });
});
