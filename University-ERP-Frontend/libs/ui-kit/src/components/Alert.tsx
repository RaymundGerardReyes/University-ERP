import React from 'react';

export interface AlertProps {
  variant?: 'info' | 'success' | 'warning' | 'danger';
  title?: string;
  children: React.ReactNode;
  onDismiss?: () => void;
  style?: React.CSSProperties;
  className?: string;
}

export const Alert: React.FC<AlertProps> = ({
  variant = 'info',
  title,
  children,
  onDismiss,
  style,
  className = '',
}) => {
  const isAssertive = variant === 'danger' || variant === 'warning';
  const palette: Record<NonNullable<AlertProps['variant']>, { bg: string; color: string; border: string }> = {
    info: { bg: 'var(--info-bg)', color: 'var(--info-text, var(--text-accent))', border: 'var(--info-border, var(--border-accent))' },
    success: { bg: 'var(--success-bg)', color: 'var(--success-text)', border: 'var(--success-border)' },
    warning: { bg: 'var(--warning-bg)', color: 'var(--warning-text)', border: 'var(--warning-border)' },
    danger: { bg: 'var(--danger-bg)', color: 'var(--danger-text)', border: 'var(--danger-border)' },
  };
  const colors = palette[variant];

  return (
    <div
      role={isAssertive ? 'alert' : 'status'}
      aria-live={isAssertive ? 'assertive' : 'polite'}
      className={`erp-alert erp-alert--${variant} ${className}`.trim()}
      style={{
        display: 'flex',
        alignItems: 'flex-start',
        justifyContent: 'space-between',
        gap: 'var(--space-3)',
        padding: 'var(--space-4)',
        borderRadius: 'var(--radius-md)',
        background: colors.bg,
        color: colors.color,
        border: `1px solid ${colors.border}`,
        ...style,
      }}
    >
      <div style={{ minWidth: 0 }}>
        {title && <strong style={{ display: 'block', marginBottom: '0.25rem' }}>{title}</strong>}
        <div>{children}</div>
      </div>
      {onDismiss && (
        <button
          type="button"
          onClick={onDismiss}
          aria-label="Dismiss notification"
          style={{
            background: 'transparent',
            border: 'none',
            color: 'inherit',
            fontSize: '1.25rem',
            lineHeight: 1,
            cursor: 'pointer',
            padding: '0.25rem',
          }}
        >
          ×
        </button>
      )}
    </div>
  );
};
