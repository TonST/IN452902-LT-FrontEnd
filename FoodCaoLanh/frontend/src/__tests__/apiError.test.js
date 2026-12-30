import { describe, it, expect } from 'vitest';
import { ApiError, toApiError } from '../shared/api/apiError';

describe('toApiError (RFC 9457 ProblemDetails parser)', () => {
  it('parses ProblemDetails response with code, detail, traceId and correlationId', () => {
    const axiosErr = {
      response: {
        status: 409,
        headers: { 'x-correlation-id': 'corr-123' },
        data: {
          title: 'Conflict',
          status: 409,
          detail: 'Shipper chỉ được nhận tối đa 2 đơn hàng cùng lúc (QT02).',
          code: 'max_concurrent_orders_reached',
          traceId: 'trace-xyz'
        }
      }
    };

    const mapped = toApiError(axiosErr);
    expect(mapped).toBeInstanceOf(ApiError);
    expect(mapped.status).toBe(409);
    expect(mapped.code).toBe('max_concurrent_orders_reached');
    expect(mapped.message).toContain('tối đa 2 đơn');
    expect(mapped.traceId).toBe('trace-xyz');
    expect(mapped.correlationId).toBe('corr-123');
  });

  it('extracts field-level validation error when detail is absent', () => {
    const axiosErr = {
      response: {
        status: 400,
        headers: {},
        data: {
          title: 'Validation Failed',
          errors: { Password: ['Mật khẩu phải có tối thiểu 8 ký tự.'] }
        }
      }
    };

    const mapped = toApiError(axiosErr);
    expect(mapped.status).toBe(400);
    expect(mapped.message).toContain('8 ký tự');
    expect(mapped.errors?.Password).toHaveLength(1);
  });

  it('handles canceled requests and network errors cleanly', () => {
    expect(toApiError({ code: 'ERR_CANCELED' }).code).toBe('request_canceled');
    expect(toApiError(new Error('Network Error')).code).toBe('network_error');
  });
});
