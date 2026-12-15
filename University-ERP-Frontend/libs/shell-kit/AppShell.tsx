import React, { useId, useState } from 'react';
import { Link, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '@university-erp/auth-sdk';

export interface NavItem {
  to: string;
  label: string;
  section?: string;
}

export interface AppShellProps {
  portalTitle: string;
  portalSubtitle?: string;
  navItems: NavItem[];
  children?: React.ReactNode;
}

export const AppShell: React.FC<AppShellProps> = ({
  portalTitle,
  portalSubtitle,
  navItems,
  children,
}) => {
  const [drawerOpen, setDrawerOpen] = useState(false);
  const navId = useId();
  const location = useLocation();
  const auth = useAuth();

  return (
    <div style={{ display: 'flex', minHeight: '100dvh', background: 'var(--bg-base)', color: 'var(--text-primary)' }}>
      <a href="#main-content" className="erp-skip-link">
        Skip to main content
      </a>

      <aside
        style={{
          width: '260px',
          flexShrink: 0,
          background: 'var(--bg-sidebar)',
          borderRight: '1px solid var(--border-color)',
          padding: 'var(--space-5)',
          display: 'flex',
          flexDirection: 'column',
          gap: 'var(--space-4)',
        }}
      >
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 'var(--space-2)' }}>
          <div>
            <strong style={{ display: 'block', color: 'var(--text-bright)', fontSize: '1.05rem' }}>{portalTitle}</strong>
            {portalSubtitle && <span style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>{portalSubtitle}</span>}
          </div>
          <button
            type="button"
            aria-expanded={drawerOpen}
            aria-controls={navId}
            aria-label="Toggle navigation menu"
            onClick={() => setDrawerOpen((prev) => !prev)}
            style={{
              background: 'transparent',
              border: '1px solid var(--border-color)',
              color: 'var(--text-primary)',
              borderRadius: 'var(--radius-sm)',
              padding: '0.35rem 0.6rem',
              cursor: 'pointer',
            }}
          >
            ☰
          </button>
        </div>

        <nav id={navId} aria-label="Primary" style={{ display: 'flex', flexDirection: 'column', gap: '0.25rem', flex: 1 }}>
          {navItems.map((item) => {
            const isActive = location.pathname === item.to || (item.to !== '/' && location.pathname.startsWith(item.to + '/'));
            return (
              <Link
                key={item.to}
                to={item.to}
                aria-current={isActive ? 'page' : undefined}
                onClick={() => setDrawerOpen(false)}
                style={{
                  padding: '0.625rem 0.875rem',
                  borderRadius: 'var(--radius-md)',
                  textDecoration: 'none',
                  fontSize: '0.9rem',
                  fontWeight: isActive ? 700 : 500,
                  color: isActive ? 'var(--text-bright)' : 'var(--text-secondary)',
                  background: isActive ? 'var(--bg-active)' : 'transparent',
                }}
              >
                {item.label}
              </Link>
            );
          })}
        </nav>

        {auth?.user && (
          <div style={{ borderTop: '1px solid var(--border-color)', paddingTop: 'var(--space-3)', fontSize: '0.8rem' }}>
            <div style={{ color: 'var(--text-primary)', fontWeight: 600 }}>{auth.user.name}</div>
            <div style={{ color: 'var(--text-muted)', marginBottom: 'var(--space-2)' }}>{auth.user.email}</div>
            <button
              type="button"
              onClick={() => auth.logout()}
              style={{
                width: '100%',
                padding: '0.5rem',
                borderRadius: 'var(--radius-sm)',
                border: '1px solid var(--border-color)',
                background: 'transparent',
                color: 'var(--text-secondary)',
                cursor: 'pointer',
              }}
            >
              Sign out
            </button>
          </div>
        )}
      </aside>

      <main id="main-content" tabIndex={-1} style={{ flex: 1, minWidth: 0, padding: 'var(--space-6)' }}>
        {children ?? <Outlet />}
      </main>
    </div>
  );
};
