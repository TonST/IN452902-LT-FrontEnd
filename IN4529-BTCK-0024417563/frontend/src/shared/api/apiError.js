/**
 * Chuẩn hóa lỗi API từ RFC 9457 ProblemDetails (CodeLab IN4529 Bài 5).
 * Mọi lỗi từ Axios hoặc mạng đều đi qua một điểm chuyển đổi duy nhất: toApiError().
 */
export class ApiError extends Error {
  constructor({
    message,
    status = 0,
    code = 'unknown_error',
    title = 'Error',
    detail = '',
    errors = null,
    traceId = null,
    correlationId = null
  }) {
    super(message || detail || title);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.title = title;
    this.detail = detail || message;
    this.errors = errors;
    this.traceId = traceId;
    this.correlationId = correlationId;
  }
}

export function toApiError(error) {
  if (error instanceof ApiError) return error;

  if (error?.response) {
    const { status, data, headers } = error.response;
    const isObj = data && typeof data === 'object';

    const fieldErrors = isObj && data.errors && typeof data.errors === 'object' ? data.errors : null;
    let firstFieldMsg = null;
    if (fieldErrors) {
      const vals = Object.values(fieldErrors).flat();
      if (vals.length > 0) firstFieldMsg = String(vals[0]);
    }

    const detail = (isObj ? (data.detail || data.message || firstFieldMsg) : (typeof data === 'string' ? data : null))
      || `Yêu cầu thất bại (HTTP ${status})`;

    return new ApiError({
      message: detail,
      status,
      code: (isObj && data.code) || `http_${status}`,
      title: (isObj && data.title) || `HTTP ${status}`,
      detail,
      errors: fieldErrors,
      traceId: isObj ? data.traceId || null : null,
      correlationId: (isObj && data.correlationId) || headers?.['x-correlation-id'] || null
    });
  }

  if (error?.code === 'ERR_CANCELED') {
    return new ApiError({
      message: 'Yêu cầu đã bị hủy.',
      status: 0,
      code: 'request_canceled',
      title: 'Canceled'
    });
  }

  return new ApiError({
    message: 'Không thể kết nối đến máy chủ FoodCaoLanh API. Vui lòng kiểm tra backend cổng 5200.',
    status: 0,
    code: 'network_error',
    title: 'Network Error'
  });
}
