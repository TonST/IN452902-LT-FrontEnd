import axios from 'axios';
import { toApiError } from './apiError';

export const SESSION_KEY = 'foodcaolanh_session_v1';
export const SESSION_UPDATED_EVENT = 'foodcaolanh:session-updated';

export function getStoredSession() {
  try {
    const raw = localStorage.getItem(SESSION_KEY);
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

export function saveStoredSession(session) {
  if (session) localStorage.setItem(SESSION_KEY, JSON.stringify(session));
  else localStorage.removeItem(SESSION_KEY);
  window.dispatchEvent(new CustomEvent(SESSION_UPDATED_EVENT, { detail: session }));
}

function createCorrelationId() {
  if (typeof crypto !== 'undefined' && crypto.randomUUID) {
    return crypto.randomUUID().replace(/-/g, '');
  }
  return `${Date.now().toString(16)}${Math.random().toString(16).slice(2, 10)}`;
}

/**
 * Axios Instance chuẩn Clean API Architecture (CodeLab IN4529 Bài 5):
 * - Gắn Bearer Access Token + X-Correlation-Id tự động
 * - Tự động xoay vòng Refresh Token khi gặp 401 (hàng đợi chống gọi trùng)
 * - Ánh xạ mọi lỗi sang ApiError chuẩn RFC 9457 ProblemDetails
 */
export const httpClient = axios.create({
  baseURL: '',
  timeout: 15000,
  headers: { 'Content-Type': 'application/json' }
});

httpClient.interceptors.request.use((config) => {
  config.headers = config.headers || {};
  config.headers['X-Correlation-Id'] = config.headers['X-Correlation-Id'] || createCorrelationId();

  if (config.skipAuth) {
    delete config.headers.Authorization;
    return config;
  }

  const explicitToken = config.explicitToken;
  const activeToken = explicitToken !== undefined ? explicitToken : getStoredSession()?.accessToken;
  if (activeToken) {
    config.headers.Authorization = `Bearer ${activeToken}`;
  }
  return config;
});

let refreshPromise = null;

async function performTokenRefresh() {
  const current = getStoredSession();
  if (!current?.refreshToken) throw new Error('missing_refresh_token');

  const { data } = await axios.post('/api/auth/refresh', { refreshToken: current.refreshToken }, {
    headers: { 'Content-Type': 'application/json' }
  });
  saveStoredSession(data);
  return data.accessToken;
}

httpClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const original = error?.config;
    const status = error?.response?.status;
    const isAuthPath = original?.url?.includes('/api/auth/login')
      || original?.url?.includes('/api/auth/refresh')
      || original?.url?.includes('/api/auth/register');

    if (status === 401 && original && !original._retried && !original.skipAuth && !isAuthPath) {
      const current = getStoredSession();
      if (current?.refreshToken) {
        original._retried = true;
        try {
          if (!refreshPromise) {
            refreshPromise = performTokenRefresh().finally(() => {
              refreshPromise = null;
            });
          }
          const newAccessToken = await refreshPromise;
          original.headers = original.headers || {};
          original.headers.Authorization = `Bearer ${newAccessToken}`;
          return httpClient(original);
        } catch {
          saveStoredSession(null);
        }
      }
    }

    return Promise.reject(toApiError(error));
  }
);

export async function api(path, { method = 'GET', body, token, signal } = {}) {
  const config = {
    url: path,
    method,
    data: body,
    signal,
    skipAuth: token === '',
    explicitToken: token !== undefined && token !== '' ? token : undefined
  };

  const res = await httpClient.request(config);
  if (res.status === 204) return null;
  return res.data;
}
