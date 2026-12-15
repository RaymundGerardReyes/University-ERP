import React from 'react';
import { Button } from './Button';
import { Modal } from './Modal';

export interface DocumentPreviewModalProps {
  isOpen: boolean;
  onClose: () => void;
  documentName: string;
  documentUrl?: string;
  filePath?: string | null;
  mimeType?: string;
}

export const DocumentPreviewModal: React.FC<DocumentPreviewModalProps> = ({
  isOpen,
  onClose,
  documentName,
  documentUrl,
  filePath,
  mimeType,
}) => {
  let resolvedUrl = documentUrl || filePath || null;

  if (resolvedUrl && !resolvedUrl.startsWith('http') && !resolvedUrl.startsWith('/api/')) {
    resolvedUrl = `/api/v1/admissions/documents/${encodeURIComponent(resolvedUrl)}`;
  }

  const isPdf =
    mimeType === 'application/pdf' ||
    /\.pdf$/i.test(documentName) ||
    Boolean(resolvedUrl && /\.pdf$/i.test(resolvedUrl));

  const isImage =
    Boolean(mimeType?.startsWith('image/')) ||
    /\.(jpg|jpeg|png|gif|webp|svg)$/i.test(documentName) ||
    Boolean(resolvedUrl && /\.(jpg|jpeg|png|gif|webp|svg)$/i.test(resolvedUrl));

  return (
    <Modal isOpen={isOpen} onClose={onClose} unstyled={true} ariaLabel={`Document Preview: ${documentName}`}>
      <div
        style={{
          width: 'min(1400px, 95dvw)',
          height: 'min(90dvh, 900px)',
          display: 'flex',
          flexDirection: 'column',
          overflow: 'hidden',
          borderRadius: '16px',
          background: 'var(--bg-surface)',
          boxShadow: '0 25px 50px -12px rgba(0, 0, 0, 0.25), 0 0 0 1px var(--border-color)',
        }}
      >
        <header
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            padding: '16px 20px',
            borderBottom: '1px solid var(--border-color)',
          }}
        >
          <div style={{ minWidth: 0 }}>
            <h2 style={{ margin: 0, fontSize: '1rem', fontWeight: 700, color: 'var(--text-primary)' }}>
              Document Preview
            </h2>
            <p
              style={{
                margin: '4px 0 0',
                fontSize: '0.8rem',
                color: 'var(--text-muted)',
                overflow: 'hidden',
                textOverflow: 'ellipsis',
                whiteSpace: 'nowrap',
              }}
              title={documentName}
            >
              {documentName}
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label="Close document preview"
            style={{
              background: 'transparent',
              border: 'none',
              fontSize: '1.5rem',
              lineHeight: 1,
              cursor: 'pointer',
              color: 'var(--text-muted)',
            }}
          >
            ×
          </button>
        </header>

        <div
          style={{
            flex: 1,
            minHeight: 0,
            overflow: 'auto',
            display: 'flex',
            justifyContent: 'center',
            alignItems: 'flex-start',
            padding: '24px',
            background: 'var(--bg-subtle, #f8fafc)',
          }}
        >
          {resolvedUrl && isPdf && (
            <iframe
              src={resolvedUrl}
              title={`Preview of ${documentName}`}
              style={{
                width: '100%',
                height: '100%',
                border: 0,
                background: '#fff',
                borderRadius: '8px',
                minHeight: '600px',
              }}
            />
          )}

          {resolvedUrl && isImage && (
            <img
              src={resolvedUrl}
              alt={documentName}
              style={{
                maxWidth: '100%',
                maxHeight: '100%',
                objectFit: 'contain',
                background: '#fff',
                borderRadius: '8px',
              }}
            />
          )}

          {!resolvedUrl && (
            <div style={{ margin: 'auto', maxWidth: '420px', textAlign: 'center' }}>
              <h3>Preview unavailable</h3>
              <p style={{ color: 'var(--text-muted)' }}>
                This document does not currently have an attached file available for preview.
              </p>
            </div>
          )}

          {resolvedUrl && !isPdf && !isImage && (
            <div style={{ margin: 'auto', textAlign: 'center' }}>
              <h3>Preview unavailable</h3>
              <p style={{ color: 'var(--text-muted)' }}>
                This file type cannot be previewed in the browser.
              </p>
              <a
                href={resolvedUrl}
                download={documentName}
                style={{
                  display: 'inline-block',
                  marginTop: '1rem',
                  padding: '0.5rem 1rem',
                  background: 'var(--brand-primary)',
                  color: 'white',
                  textDecoration: 'none',
                  borderRadius: '4px',
                }}
              >
                Download file
              </a>
            </div>
          )}
        </div>

        <footer
          style={{
            display: 'flex',
            justifyContent: 'flex-end',
            gap: '8px',
            padding: '12px 20px',
            borderTop: '1px solid var(--border-color)',
          }}
        >
          {resolvedUrl && (
            <a
              href={resolvedUrl}
              download={documentName}
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                padding: '8px 16px',
                textDecoration: 'none',
                color: 'var(--text-primary)',
                fontWeight: 600,
              }}
            >
              Download
            </a>
          )}
          <Button variant="primary" onClick={onClose}>
            Close
          </Button>
        </footer>
      </div>
    </Modal>
  );
};
