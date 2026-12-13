import { useAuth } from '@university-erp/auth-sdk';
import { useEffect, useState } from 'react';
import { Link, Outlet, useLocation } from 'react-router-dom';

export const AppShell = () => {
  const { identity, logout } = useAuth();
  const location = useLocation();
  const [isMobileOpen, setIsMobileOpen] = useState(false);

  // Initialize theme from localStorage or system preference
  const [theme, setTheme] = useState(() => {
    return localStorage.getItem('theme') || 'light';
  });

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', theme);
    localStorage.setItem('theme', theme);
  }, [theme]);

  const toggleTheme = () => setTheme(prev => (prev === 'light' ? 'dark' : 'light'));
  const closeMobileMenu = () => setIsMobileOpen(false);

  const navItems = [
    { label: 'Executive Dashboard', path: '/dashboard', section: 'Overview' },
    { label: 'Reports', path: '/reports', section: 'Overview' },
    { label: 'Platform Monitoring', path: '/monitoring', section: 'Overview' },
  
    { label: 'User Administration', path: '/users', section: 'Access Control' },
    { label: 'Role Administration', path: '/roles', section: 'Access Control' },
    { label: 'Identity & Security', path: '/identity', section: 'Access Control' },
  
    { label: 'Organization Management', path: '/organization', section: 'Master Data' },
    { label: 'Academic Configuration', path: '/academic-config', section: 'Master Data' },
  
    { label: 'Workflow Management', path: '/workflows', section: 'Platform Operations' },
    { label: 'Integration Management', path: '/integration', section: 'Platform Operations' },
    { label: 'System Administration', path: '/system', section: 'Platform Operations' },
    { label: 'Audit & Compliance', path: '/audit', section: 'Platform Operations' },

    { label: 'Employee Management', path: '/employees', section: 'Campus Operations' },
    { label: 'Asset Registry', path: '/assets', section: 'Campus Operations' },
    { label: 'Facility Booking', path: '/facility', section: 'Campus Operations' },
    { label: 'Stock Management', path: '/stock', section: 'Campus Operations' },
    { label: 'Purchase Orders', path: '/purchase-orders', section: 'Campus Operations' },
    { label: 'Fleet Management', path: '/fleet', section: 'Campus Operations' },
    { label: 'Canteen Orders', path: '/canteen', section: 'Campus Operations' },

    { label: 'Admissions Processing', path: '/admissions-processing', section: 'Academic Governance' },
    { label: 'Registrar Workspace', path: '/registrar-workspace', section: 'Academic Governance' },
  ];

  const sections = ['Overview', 'Access Control', 'Master Data', 'Platform Operations', 'Campus Operations', 'Academic Governance'];

  return (
    <div className="app-layout">
      {/* Mobile Top Header */}
      <header className="mobile-header-bar">
        <button className="icon-btn" onClick={() => setIsMobileOpen(true)} aria-label="Open Navigation Menu">
          ☰
        </button>
        <span style={{ fontWeight: 700, color: 'var(--brand-primary)' }}>University ERP</span>
        <button className="icon-btn" onClick={toggleTheme} aria-label="Toggle Theme">
          {theme === 'light' ? '🌙' : '☀️'}
        </button>
      </header>

      {/* Primary Navigation Sidebar */}
      <aside className={`sidebar ${isMobileOpen ? 'open' : ''}`}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.75rem', padding: '0 0.5rem' }}>
          <div>
            <h1 style={{ fontSize: '1.15rem', fontWeight: 700, margin: 0, color: 'var(--brand-primary)' }}>
              University ERP
            </h1>
            <span style={{ fontSize: '0.75rem', color: 'var(--text-muted)', fontWeight: 500 }}>Control Plane</span>
          </div>
          <button className="icon-btn mobile-menu-btn" onClick={closeMobileMenu} aria-label="Close Navigation Sidebar">
            ✕
          </button>
        </div>

        <div style={{ flex: 1, display: 'flex', flexDirection: 'column', gap: 'var(--space-1)', overflowY: 'auto' }}>
          {sections.map(section => (
            <div key={section} style={{ marginBottom: '1rem' }}>
              <div className="nav-section-label">
                {section}
              </div>
              {navItems.filter(item => item.section === section).map(item => {
                const isActive = location.pathname.startsWith(item.path);
                return (
                  <Link
                    key={item.path}
                    to={item.path}
                    onClick={closeMobileMenu}
                    className={`nav-item ${isActive ? 'active' : ''}`}
                  >
                    {item.label}
                  </Link>
                );
              })}
            </div>
          ))}
        </div>

        {/* Footer Actions (Theme Switcher & User Profile) */}
        <div style={{ marginTop: 'auto', paddingTop: 'var(--space-4)', borderTop: '1px solid var(--border-color)', display: 'flex', flexDirection: 'column', gap: 'var(--space-4)' }}>
          <button
            onClick={toggleTheme}
            className="icon-btn"
            style={{ width: '100%', justifyContent: 'center', gap: 'var(--space-2)', padding: 'var(--space-2)', fontSize: '0.85rem' }}
          >
            {theme === 'light' ? '🌙 Dark Mode' : '☀️ Light Mode'}
          </button>

          <div className="user-card">
            <div className="user-avatar">
              {identity?.name?.charAt(0) || 'E'}
            </div>
            <div className="user-info">
              <div className="user-name">
                {identity?.name || 'Enterprise Admin'}
              </div>
              <div className="user-id">{identity?.id || 'ID-UNKNOWN'}</div>
            </div>
          </div>
          
          <button onClick={logout} className="logout-btn">
            Logout
          </button>
        </div>
      </aside>

      {/* Main Page Area */}
      <main className="main-content">
        <div className="content-container">
          <Outlet />
        </div>
      </main>

      {/* Mobile Drawer Overlay */}
      {isMobileOpen && (
        <div
          onClick={closeMobileMenu}
          style={{
            position: 'fixed',
            inset: 0,
            backgroundColor: 'rgba(15, 23, 42, 0.4)',
            backdropFilter: 'blur(2px)',
            zIndex: 40
          }}
        />
      )}
    </div>
  );
};