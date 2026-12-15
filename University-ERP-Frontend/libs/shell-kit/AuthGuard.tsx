import React, { useEffect } from 'react';
import { Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '@university-erp/auth-sdk';
import { portalRegistry } from './portalRegistry';

export interface AuthGuardProps {
  children?: React.ReactNode;
  allowedRoles?: string[];
}

function resolvePortalExpectedRoles(origin: string, hostname: string, pathname: string): string[] {
  const matches = (url: string, prefix: string) =>
    origin === url || hostname.startsWith(prefix) || pathname.startsWith(`/${prefix}`);

  if (matches(portalRegistry.admin.url, 'admin')) return ['Admin'];
  if (matches(portalRegistry.faculty.url, 'faculty')) return ['Faculty'];
  if (matches(portalRegistry.admissions.url, 'admissions')) return ['Admissions', 'Faculty', 'Registrar'];
  if (matches(portalRegistry.finance.url, 'finance')) return ['Finance'];
  if (matches(portalRegistry.registrar.url, 'registrar')) return ['Registrar'];
  if (matches(portalRegistry.applicant.url, 'applicant')) return ['Applicant'];
  if (matches(portalRegistry.student.url, 'student')) return ['Student'];
  if (matches(portalRegistry.library.url, 'library')) return ['Student', 'Faculty', 'Librarian', 'Registrar'];
  if (matches(portalRegistry.lms.url, 'lms')) return ['Student', 'Faculty', 'ROLE_INSTRUCTOR', 'ROLE_LMS_ADMIN'];
  if (matches(portalRegistry.governance.url, 'governance')) return ['Governance'];
  if (matches(portalRegistry.platform.url, 'platform')) return ['PlatformAdmin'];
  if (matches(portalRegistry.security.url, 'security')) return ['Security', 'Governance'];
  if (matches(portalRegistry.payment.url, 'payment')) return ['Finance', 'Applicant', 'Student'];
  return [];
}

export const AuthGuard: React.FC<AuthGuardProps> = ({ children, allowedRoles }) => {
  const auth = useAuth() as any;
  const user = auth?.user || auth?.identity;
  const isAuthenticated = Boolean(auth?.isAuthenticated);
  const location = useLocation();

  useEffect(() => {
    if (!isAuthenticated) {
      const identityUrl = portalRegistry.identity.url;
      const returnTo = encodeURIComponent(window.location.origin + location.pathname);
      window.location.href = `${identityUrl}/login?redirect_uri=${returnTo}`;
    }
  }, [isAuthenticated, location.pathname]);

  if (!isAuthenticated) {
    return null;
  }

  const expectedRoles = resolvePortalExpectedRoles(
    window.location.origin,
    window.location.hostname,
    location.pathname
  );

  const userRoles: string[] = user?.roles || (user?.role ? [user.role] : []);
  const requiredRoles = allowedRoles && allowedRoles.length > 0 ? allowedRoles : expectedRoles;

  if (requiredRoles.length > 0) {
    const hasDirectAccess = requiredRoles.some((r) => userRoles.includes(r));
    const isAdminOverride = userRoles.includes('Admin') && !requiredRoles.includes('Applicant');

    if (!hasDirectAccess && !isAdminOverride) {
      return (
        <div
          role="alert"
          style={{
            display: 'flex',
            flexDirection: 'column',
            alignItems: 'center',
            justifyContent: 'center',
            minHeight: '100vh',
            background: '#0f172a',
            color: 'white',
            fontFamily: 'system-ui, sans-serif',
            padding: '2rem',
            textAlign: 'center',
          }}
        >
          <h1 style={{ fontSize: '3rem', margin: '0 0 1rem 0' }}>403 Forbidden</h1>
          <p style={{ fontSize: '1.25rem', color: '#cbd5e1', marginBottom: '2rem' }}>
            Your current role ({userRoles.join(', ') || 'None'}) does not have permission to access this resource.
          </p>
          <button
            type="button"
            onClick={() => {
              if (typeof auth?.logout === 'function') {
                auth.logout();
              } else {
                localStorage.removeItem('global_identity_token');
              }
              window.location.href = `${portalRegistry.identity.url}/login`;
            }}
            style={{
              padding: '0.75rem 1.5rem',
              background: '#6366f1',
              color: 'white',
              border: 'none',
              borderRadius: '8px',
              cursor: 'pointer',
              fontSize: '1rem',
              minHeight: '48px',
            }}
          >
            Sign in with a different account
          </button>
        </div>
      );
    }
  }

  return children ? <>{children}</> : <Outlet />;
};
