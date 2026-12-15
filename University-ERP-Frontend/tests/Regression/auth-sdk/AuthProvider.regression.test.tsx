import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';

vi.mock('@university-erp/core-logger', () => ({
  createLogger: () => ({ info: vi.fn(), error: vi.fn(), debug: vi.fn(), warn: vi.fn() }),
}));

import { AuthProvider } from '../../../libs/auth-sdk/react/AuthProvider';
import { useAuth } from '../../../libs/auth-sdk/react/useAuth';

function makeJwt(payload: Record<string, unknown>): string {
  const b64 = (obj: Record<string, unknown>) =>
    btoa(JSON.stringify(obj)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
  return `${b64({ alg: 'HS256', typ: 'JWT' })}.${b64(payload)}.signature`;
}

const AuthProbe: React.FC = () => {
  const { isAuthenticated, user } = useAuth();
  return (
    <div>
      <span data-testid="auth-state">{isAuthenticated ? 'AUTHENTICATED' : 'ANONYMOUS'}</span>
      <span data-testid="auth-name">{user?.name ?? 'NONE'}</span>
      <span data-testid="auth-roles">{(user?.roles ?? []).join(',') || 'NONE'}</span>
    </div>
  );
};

describe('Track A AuthProvider Security Regressions', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it('clears malformed JWT and never falls back to mock Jane Doe user', async () => {
    localStorage.setItem('global_identity_token', 'not-a-valid-jwt');
    render(<AuthProvider><AuthProbe /></AuthProvider>);

    await waitFor(() => {
      expect(screen.getByTestId('auth-state')).toHaveTextContent('ANONYMOUS');
    });
    expect(screen.getByTestId('auth-name')).toHaveTextContent('NONE');
    expect(screen.queryByText(/Jane Doe/i)).not.toBeInTheDocument();
    expect(localStorage.getItem('global_identity_token')).toBeNull();
  });

  it('rejects expired JWT and removes token from storage', async () => {
    const expiredToken = makeJwt({
      sub: 'user-1',
      email: 'admin@university.edu',
      name: 'Expired Admin',
      role: 'Admin',
      exp: Math.floor(Date.now() / 1000) - 60,
    });
    localStorage.setItem('global_identity_token', expiredToken);

    render(<AuthProvider><AuthProbe /></AuthProvider>);

    await waitFor(() => {
      expect(screen.getByTestId('auth-state')).toHaveTextContent('ANONYMOUS');
    });
    expect(localStorage.getItem('global_identity_token')).toBeNull();
  });

  it('uses explicit JWT role claim and never infers Admin from admin@ email prefix', async () => {
    const token = makeJwt({
      sub: 'user-2',
      email: 'admin@university.edu',
      name: 'Applicant User',
      role: 'Applicant',
      exp: Math.floor(Date.now() / 1000) + 3600,
    });
    localStorage.setItem('global_identity_token', token);

    render(<AuthProvider><AuthProbe /></AuthProvider>);

    await waitFor(() => {
      expect(screen.getByTestId('auth-state')).toHaveTextContent('AUTHENTICATED');
    });
    expect(screen.getByTestId('auth-roles')).toHaveTextContent('Applicant');
  });
});
