import { createLogger } from '@university-erp/core-logger';
import { ReactNode, useEffect, useState } from 'react';
import { AuthContext, Identity } from './AuthContext';

const logger = createLogger('auth-sdk', 'AuthProvider');

const TOKEN_STORAGE_KEY = 'global_identity_token';
const MS_ROLE_CLAIM = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

function decodeJwtPayload(token: string): Record<string, unknown> | null {
  const parts = token.split('.');
  if (parts.length !== 3 || !parts[1]) return null;
  try {
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const padded = base64.padEnd(Math.ceil(base64.length / 4) * 4, '=');
    const jsonPayload = decodeURIComponent(
      window
        .atob(padded)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    const parsed = JSON.parse(jsonPayload);
    return parsed && typeof parsed === 'object' ? (parsed as Record<string, unknown>) : null;
  } catch {
    return null;
  }
}

function extractRoles(payload: Record<string, unknown>): string[] {
  const raw = payload.role ?? payload[MS_ROLE_CLAIM];
  if (Array.isArray(raw)) {
    return raw.filter((r): r is string => typeof r === 'string' && r.trim().length > 0);
  }
  if (typeof raw === 'string' && raw.trim().length > 0) {
    return [raw.trim()];
  }
  return [];
}

export const AuthProvider = ({ children }: { children: ReactNode }) => {
  const [identity, setIdentity] = useState<Identity | null>(null);
  const [isInitializing, setIsInitializing] = useState(true);

  useEffect(() => {
    logger.debug('Initializing federated identity state...');

    let token = localStorage.getItem(TOKEN_STORAGE_KEY);

    if (window.location.hash.includes('token=')) {
      const fragmentParams = new URLSearchParams(window.location.hash.substring(1));
      const tokenFromFragment = fragmentParams.get('token');
      if (tokenFromFragment) {
        token = tokenFromFragment;
        localStorage.setItem(TOKEN_STORAGE_KEY, token);
        logger.info('Received identity token via cross-origin handoff.');
        window.history.replaceState(null, '', window.location.pathname + window.location.search);
      }
    }

    if (token) {
      const payload = decodeJwtPayload(token);
      const exp = typeof payload?.exp === 'number' ? payload.exp : null;
      const isExpired = exp !== null && exp * 1000 <= Date.now();

      if (!payload || isExpired) {
        logger.warn(isExpired ? 'Identity token has expired; clearing session.' : 'Malformed identity token; clearing session.');
        localStorage.removeItem(TOKEN_STORAGE_KEY);
        setIdentity(null);
      } else {
        const userEmail = typeof payload.email === 'string' ? payload.email : '';
        const userName = typeof payload.name === 'string' && payload.name.trim() ? payload.name : userEmail || 'Authenticated User';
        const roles = extractRoles(payload);

        logger.info('Global Identity session decoded.');
        setIdentity({
          id: typeof payload.sub === 'string' && payload.sub ? payload.sub : 'ID-UNKNOWN',
          name: userName,
          email: userEmail,
          emailVerified: true,
          roles,
        });
      }
    } else {
      logger.warn('No active identity session found.');
    }

    setIsInitializing(false);
  }, []);

  const login = () => {
    logger.info('Redirecting to Identity Portal for Authentication...');
    const identityUrl = (import.meta as any).env?.VITE_IDENTITY_PORTAL_URL || '/identity-portal';
    const returnTo = encodeURIComponent(window.location.origin + window.location.pathname);
    window.location.href = `${identityUrl}/login?redirect_uri=${returnTo}`;
  };

  const logout = () => {
    logger.warn('Identity logged out. Destroying global session.');
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    setIdentity(null);
  };

  if (isInitializing) {
    return <div style={{ color: 'var(--text-secondary)', padding: '2rem' }}>Establishing Identity...</div>;
  }

  return (
    <AuthContext.Provider value={{ identity, user: identity, isAuthenticated: !!identity, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
};
