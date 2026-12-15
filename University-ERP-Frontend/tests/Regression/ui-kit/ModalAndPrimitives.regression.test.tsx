import React from 'react';
import { describe, it, expect, vi } from 'vitest';
import { render, screen, fireEvent } from '@testing-library/react';
import { Alert, Button, FormInput, Modal, Select, Table } from '../../../libs/ui-kit/src';

describe('Track A Modern Web UI-Kit Primitives', () => {
  it('renders native <dialog> via showModal and notifies onClose on close event', () => {
    const onClose = vi.fn();
    render(
      <Modal isOpen={true} onClose={onClose} title="Confirm Action">
        <p>Modal content body</p>
      </Modal>
    );

    const dialog = document.querySelector('dialog') as HTMLDialogElement;
    expect(dialog).not.toBeNull();
    expect(dialog.hasAttribute('open')).toBe(true);
    expect(dialog.getAttribute('role')).toBeNull();
    expect(screen.getByText('Confirm Action')).toBeInTheDocument();

    dialog.close();
    expect(onClose).toHaveBeenCalledTimes(1);
  });

  it('closes fallback backdrop clicks only outside dialog bounding rect and ignores inside-padding clicks', () => {
    const onClose = vi.fn();
    render(
      <Modal isOpen={true} onClose={onClose} title="Backdrop Guard">
        <p>Inner content</p>
      </Modal>
    );

    const dialog = document.querySelector('dialog') as HTMLDialogElement;
    vi.spyOn(dialog, 'getBoundingClientRect').mockReturnValue({
      left: 100,
      right: 500,
      top: 100,
      bottom: 400,
      width: 400,
      height: 300,
      x: 100,
      y: 100,
      toJSON: () => ({}),
    });

    // Click inside dialog padding (target === dialog, but inside bounding box) -> must stay open
    fireEvent.pointerDown(dialog, { clientX: 110, clientY: 110 });
    fireEvent.pointerUp(dialog, { clientX: 110, clientY: 110 });
    expect(onClose).not.toHaveBeenCalled();

    // Click outside bounding box -> must close
    fireEvent.pointerDown(dialog, { clientX: 20, clientY: 20 });
    fireEvent.pointerUp(dialog, { clientX: 20, clientY: 20 });
    expect(onClose).toHaveBeenCalledTimes(1);
  });

  it('wires FormInput label/hint/error via useId and aria-invalid', () => {
    render(<FormInput label="Student Email" error="Email is required" />);
    const input = screen.getByLabelText('Student Email');
    expect(input).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByRole('alert')).toHaveTextContent('Email is required');
  });

  it('does not leak invalid HTML size attribute on Button and renders accessible Alert & Table', () => {
    render(
      <div>
        <Button size="small">Compact</Button>
        <Alert variant="danger">Payment rejected</Alert>
        <Select label="Role" options={[{ value: 'Applicant', label: 'Applicant' }]} />
        <Table ariaLabel="Ledger Table">
          <thead><tr><th>ID</th></tr></thead>
          <tbody><tr><td>1</td></tr></tbody>
        </Table>
      </div>
    );

    const btn = screen.getByRole('button', { name: 'Compact' });
    expect(btn.hasAttribute('size')).toBe(false);
    expect(screen.getByRole('alert')).toHaveTextContent('Payment rejected');
    expect(screen.getByLabelText('Role')).toBeInTheDocument();
    const region = screen.getByRole('region', { name: 'Ledger Table' });
    expect(region).toHaveAttribute('tabindex', '0');
    fireEvent.focus(region);
  });
});
