import React, { createContext, useContext, useState, useEffect, useCallback } from 'react';
import {
  api,
  CART_KEY,
  getStoredSession,
  saveStoredSession,
  SESSION_UPDATED_EVENT
} from '../api/client';

const AppContext = createContext(null);

function parseHash() {
  const raw = window.location.hash.replace(/^#/, '') || '/overview';
  const [pathPart] = raw.split('?');
  return pathPart.startsWith('/') ? pathPart : '/' + pathPart;
}

export function AppProvider({ children }) {
  const [session, setSessionState] = useState(getStoredSession);
  const [route, setRoute] = useState(parseHash);
  const [toasts, setToasts] = useState([]);
  const [modal, setModal] = useState(null);
  const [cart, setCart] = useState(() => {
    try {
      return JSON.parse(localStorage.getItem(CART_KEY)) || { restaurantId: null, restaurantName: '', items: [], couponCode: '' };
    } catch {
      return { restaurantId: null, restaurantName: '', items: [], couponCode: '' };
    }
  });

  useEffect(() => {
    localStorage.setItem(CART_KEY, JSON.stringify(cart));
  }, [cart]);

  useEffect(() => {
    const onHash = () => setRoute(parseHash());
    window.addEventListener('hashchange', onHash);
    return () => window.removeEventListener('hashchange', onHash);
  }, []);

  useEffect(() => {
    const onSessionSync = (evt) => setSessionState(evt.detail ?? getStoredSession());
    window.addEventListener(SESSION_UPDATED_EVENT, onSessionSync);
    return () => window.removeEventListener(SESSION_UPDATED_EVENT, onSessionSync);
  }, []);

  const navigate = useCallback((path) => {
    const target = path.startsWith('/') ? path : '/' + path;
    window.location.hash = '#' + target;
    setRoute(target);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }, []);

  const toast = useCallback((msg, type = 'info') => {
    const id = Date.now() + Math.random();
    setToasts(prev => [...prev, { id, msg, type }]);
    setTimeout(() => setToasts(prev => prev.filter(t => t.id !== id)), 4500);
  }, []);

  const openModal = useCallback((config) => setModal(config), []);
  const closeModal = useCallback(() => setModal(null), []);

  const setSession = useCallback((s) => {
    setSessionState(s);
    saveStoredSession(s);
  }, []);

  const defaultRouteForRole = (role) => {
    if (role === 'Restaurant') return '/restaurant/dashboard';
    if (role === 'Driver') return '/driver/home';
    if (role === 'Admin') return '/admin/reports';
    return '/customer/home';
  };

  const logout = useCallback(async () => {
    const current = getStoredSession();
    try {
      await api('/api/auth/logout', {
        method: 'POST',
        body: { refreshToken: current?.refreshToken || null }
      });
    } catch { /* ignore */ }
    setSession(null);
    toast('Đã đăng xuất và thu hồi phiên đăng nhập.');
    navigate('/customer/home');
  }, [setSession, toast, navigate]);

  const addToCart = useCallback((rest, item) => {
    if (!item.isAvailable) {
      toast('Món này hiện tạm hết hàng.', 'warn');
      return;
    }

    const commitNewCart = () => {
      setCart({
        restaurantId: rest.id,
        restaurantName: rest.name,
        couponCode: '',
        items: [{ menuItemId: item.id, name: item.name, price: item.price, quantity: 1, note: '' }]
      });
      toast(`Đã tạo giỏ mới từ ${rest.name}`);
    };

    setCart(prev => {
      // QT01 (ĐT18): Mỗi đơn hàng chỉ gồm món của một quán duy nhất
      if (prev.restaurantId && prev.restaurantId !== rest.id && prev.items.length > 0) {
        openModal({
          title: 'Đổi quán trong giỏ hàng?',
          message: `Theo quy tắc QT01 (mỗi đơn chỉ gồm món của một quán), giỏ hiện có món của "${prev.restaurantName}". Xóa giỏ cũ để đặt món từ "${rest.name}"?`,
          confirmLabel: 'Tạo giỏ mới',
          danger: true,
          onConfirm: commitNewCart
        });
        return prev;
      }
      const idx = prev.items.findIndex(x => x.menuItemId === item.id);
      const next = [...prev.items];
      if (idx >= 0) next[idx] = { ...next[idx], quantity: next[idx].quantity + 1 };
      else next.push({ menuItemId: item.id, name: item.name, price: item.price, quantity: 1, note: '' });
      toast(`Đã thêm "${item.name}" vào giỏ`);
      return { ...prev, restaurantId: rest.id, restaurantName: rest.name, items: next };
    });
  }, [toast, openModal]);

  const updateCartItem = useCallback((menuItemId, delta, note) => {
    setCart(prev => {
      const next = prev.items
        .map(it => it.menuItemId !== menuItemId ? it : {
          ...it,
          quantity: delta !== null ? it.quantity + delta : it.quantity,
          note: note !== undefined ? note : it.note
        })
        .filter(it => it.quantity > 0);
      return next.length ? { ...prev, items: next } : { restaurantId: null, restaurantName: '', items: [], couponCode: '' };
    });
  }, []);

  const clearCart = useCallback(() => {
    setCart({ restaurantId: null, restaurantName: '', items: [], couponCode: '' });
  }, []);

  return (
    <AppContext.Provider value={{
      session, setSession, logout, defaultRouteForRole,
      route, navigate,
      toast, toasts,
      modal, openModal, closeModal,
      cart, setCart, addToCart, updateCartItem, clearCart
    }}>
      {children}
    </AppContext.Provider>
  );
}

export function useApp() {
  return useContext(AppContext);
}
