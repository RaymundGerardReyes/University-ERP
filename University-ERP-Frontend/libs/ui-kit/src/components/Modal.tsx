import React, { useEffect, useId, useRef } from 'react';

export interface ModalProps {
  isOpen: boolean;
  onClose: () => void;
  children: React.ReactNode;
  unstyled?: boolean;
  title?: string;
  ariaLabel?: string;
}

export const Modal: React.FC<ModalProps> = ({
  isOpen,
  onClose,
  children,
  unstyled = false,
  title,
  ariaLabel,
}) => {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const pointerDownOnBackdropRef = useRef(false);
  const titleId = useId();

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;

    if (isOpen) {
      if (!dialog.open) {
        dialog.showModal();
      }
    } else if (dialog.open) {
      dialog.close();
    }
  }, [isOpen]);

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;

    const handleClose = () => {
      onClose();
    };

    const supportsClosedBy = typeof HTMLDialogElement !== 'undefined' && 'closedBy' in HTMLDialogElement.prototype;

    const isOutsideDialog = (e: PointerEvent) => {
      const rect = dialog.getBoundingClientRect();
      return e.clientX < rect.left || e.clientX > rect.right || e.clientY < rect.top || e.clientY > rect.bottom;
    };

    const handlePointerDown = (e: PointerEvent) => {
      if (supportsClosedBy) return;
      pointerDownOnBackdropRef.current = isOutsideDialog(e);
    };

    const handlePointerUp = (e: PointerEvent) => {
      if (supportsClosedBy) return;
      if (pointerDownOnBackdropRef.current && isOutsideDialog(e) && dialog.open) {
        dialog.close();
      }
      pointerDownOnBackdropRef.current = false;
    };

    dialog.addEventListener('close', handleClose);
    dialog.addEventListener('pointerdown', handlePointerDown);
    dialog.addEventListener('pointerup', handlePointerUp);

    return () => {
      dialog.removeEventListener('close', handleClose);
      dialog.removeEventListener('pointerdown', handlePointerDown);
      dialog.removeEventListener('pointerup', handlePointerUp);
    };
  }, [onClose]);

  if (!isOpen) return null;

  return (
    <dialog
      ref={dialogRef}
      className={unstyled ? 'erp-dialog erp-dialog--unstyled' : 'erp-dialog'}
      aria-labelledby={title ? titleId : undefined}
      aria-label={!title ? (ariaLabel || 'Dialog') : undefined}
      {...({ closedby: 'any' } as Record<string, string>)}
    >
      {title && (
        <div className="erp-dialog__header">
          <h2 id={titleId} className="erp-dialog__title">{title}</h2>
          <button type="button" className="erp-dialog__close" aria-label="Close dialog" onClick={onClose}>
            ×
          </button>
        </div>
      )}
      <div className={unstyled ? undefined : 'erp-dialog__body'}>
        {children}
      </div>
    </dialog>
  );
};
