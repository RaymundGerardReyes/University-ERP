import React, { useId } from 'react';

export interface FormInputProps extends React.InputHTMLAttributes<HTMLInputElement> {
  label?: string;
  hint?: string;
  error?: string;
}

export const FormInput = React.forwardRef<HTMLInputElement, FormInputProps>(
  ({ label, hint, error, id, style, className = '', 'aria-describedby': ariaDescribedBy, ...props }, ref) => {
    const generatedId = useId();
    const inputId = id || generatedId;
    const hintId = hint ? `${inputId}-hint` : undefined;
    const errorId = error ? `${inputId}-error` : undefined;
    const describedBy = [ariaDescribedBy, hintId, errorId].filter(Boolean).join(' ') || undefined;

    const inputEl = (
      <input
        ref={ref}
        id={inputId}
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
          ...style,
        }}
        {...props}
      />
    );

    if (!label && !hint && !error) {
      return inputEl;
    }

    return (
      <div className="erp-form-field">
        {label && (
          <label htmlFor={inputId} className="erp-form-label">
            {label}
          </label>
        )}
        {inputEl}
        {hint && !error && (
          <p id={hintId} className="erp-form-hint">
            {hint}
          </p>
        )}
        {error && (
          <p id={errorId} role="alert" className="erp-form-error">
            {error}
          </p>
        )}
      </div>
    );
  }
);
FormInput.displayName = 'FormInput';
