import React, { useId } from 'react';

export interface SelectOption {
  value: string;
  label: string;
  disabled?: boolean;
}

export interface SelectProps extends React.SelectHTMLAttributes<HTMLSelectElement> {
  label?: string;
  hint?: string;
  error?: string;
  options?: SelectOption[];
}

export const Select = React.forwardRef<HTMLSelectElement, SelectProps>(
  ({ label, hint, error, options, children, id, style, className = '', 'aria-describedby': ariaDescribedBy, ...props }, ref) => {
    const generatedId = useId();
    const selectId = id || generatedId;
    const hintId = hint ? `${selectId}-hint` : undefined;
    const errorId = error ? `${selectId}-error` : undefined;
    const describedBy = [ariaDescribedBy, hintId, errorId].filter(Boolean).join(' ') || undefined;

    const selectEl = (
      <select
        ref={ref}
        id={selectId}
        className={`erp-form-input ${error ? 'erp-form-input--error' : ''} ${className}`.trim()}
        aria-invalid={error ? true : props['aria-invalid']}
        aria-describedby={describedBy}
        style={{
          padding: '0.625rem 0.75rem',
          minHeight: '48px',
          fontSize: 'max(1rem, 1em)',
          border: `1px solid ${error ? 'var(--danger-border, #f87171)' : 'var(--border-color)'}`,
          borderRadius: 'var(--radius-sm, 6px)',
          width: '100%',
          backgroundColor: 'var(--bg-surface)',
          color: 'var(--text-primary)',
          ...style,
        }}
        {...props}
      >
        {options
          ? options.map((opt) => (
              <option key={opt.value} value={opt.value} disabled={opt.disabled}>
                {opt.label}
              </option>
            ))
          : children}
      </select>
    );

    if (!label && !hint && !error) return selectEl;

    return (
      <div className="erp-form-field">
        {label && <label htmlFor={selectId} className="erp-form-label">{label}</label>}
        {selectEl}
        {hint && !error && <p id={hintId} className="erp-form-hint">{hint}</p>}
        {error && <p id={errorId} role="alert" className="erp-form-error">{error}</p>}
      </div>
    );
  }
);
Select.displayName = 'Select';
