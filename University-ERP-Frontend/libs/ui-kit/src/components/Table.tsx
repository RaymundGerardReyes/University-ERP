import React from 'react';

export interface TableProps extends React.TableHTMLAttributes<HTMLTableElement> {
  ariaLabel?: string;
  caption?: string;
}

export const Table: React.FC<TableProps> = ({
  style,
  className = '',
  ariaLabel,
  caption,
  children,
  ...props
}) => (
  <div
    tabIndex={0}
    role="region"
    aria-label={ariaLabel || caption || 'Data table'}
    className="erp-table-wrapper"
  >
    <table
      className={`premium-table ${className}`.trim()}
      style={{ width: '100%', borderCollapse: 'collapse', textAlign: 'left', ...style }}
      {...props}
    >
      {caption && <caption className="erp-table-caption">{caption}</caption>}
      {children}
    </table>
  </div>
);
