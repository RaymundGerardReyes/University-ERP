import React from 'react';
import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';

const mockGet = vi.fn();

vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: (...args: any[]) => mockGet(...args),
  },
}));

vi.mock('@university-erp/ui-kit', () => ({
  Badge: ({ children }: any) => <span>{children}</span>,
  Button: ({ children, onClick, disabled }: any) => (
    <button onClick={onClick} disabled={disabled}>{children}</button>
  ),
  Card: ({ children }: any) => <div>{children}</div>,
}));

import PaymentGatewayApp from '../../../apps/payment-gateway/src/App';

describe('PaymentGateway App (Regression & Lifecycle)', () => {
  const originalLocation = window.location;

  beforeEach(() => {
    mockGet.mockReset();
  });

  afterEach(() => {
    Object.defineProperty(window, 'location', { value: originalLocation, writable: true });
  });

  it('shows clear error state when sessionId query param is missing', async () => {
    render(
      <MemoryRouter initialEntries={['/']}>
        <PaymentGatewayApp />
      </MemoryRouter>
    );

    expect(await screen.findByText(/Session Issue/i)).toBeInTheDocument();
    expect(mockGet).not.toHaveBeenCalled();
  });

  it('redirects to safe returnUrl when payment is verified instead of calling window.close()', async () => {
    const assignMock = vi.fn();
    Object.defineProperty(window, 'location', {
      value: { ...originalLocation, assign: assignMock },
      writable: true,
    });

    mockGet.mockImplementation((url: string) => {
      if (url.endsWith('/qr')) return Promise.resolve({ data: { qrPayload: 'QR-DATA' } });
      return Promise.resolve({
        data: {
          sessionId: 'SESS-1234567890123456',
          invoiceId: 'INV-001',
          applicantId: 'APP-001',
          amount: 500,
          currency: 'PHP',
          purpose: 'ApplicationFee',
          status: 'Paid',
          expiresAtUtc: '2026-12-31T00:00:00Z',
          returnUrl: '/payment-return?sessionId=SESS-1234567890123456',
        },
      });
    });

    render(
      <MemoryRouter initialEntries={['/?sessionId=SESS-1234567890123456']}>
        <PaymentGatewayApp />
      </MemoryRouter>
    );

    expect(await screen.findByText(/Payment Verified!/i)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: /Done & Return to Portal/i }));

    expect(assignMock).toHaveBeenCalledWith('/payment-return?sessionId=SESS-1234567890123456');
  });

  it('rejects javascript: returnUrl to prevent open-redirect/XSS', async () => {
    const assignMock = vi.fn();
    const backMock = vi.spyOn(window.history, 'back').mockImplementation(() => {});
    Object.defineProperty(window, 'location', {
      value: { ...originalLocation, assign: assignMock },
      writable: true,
    });

    mockGet.mockImplementation((url: string) => {
      if (url.endsWith('/qr')) return Promise.resolve({ data: { qrPayload: 'QR-DATA' } });
      return Promise.resolve({
        data: {
          sessionId: 'SESS-XSS-123456789012',
          invoiceId: 'INV-002',
          applicantId: 'APP-002',
          amount: 500,
          currency: 'PHP',
          purpose: 'ApplicationFee',
          status: 'Paid',
          expiresAtUtc: '2026-12-31T00:00:00Z',
          returnUrl: 'javascript:alert(1)',
        },
      });
    });

    render(
      <MemoryRouter initialEntries={['/?sessionId=SESS-XSS-123456789012']}>
        <PaymentGatewayApp />
      </MemoryRouter>
    );

    expect(await screen.findByText(/Payment Verified!/i)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: /Done & Return to Portal/i }));

    expect(assignMock).not.toHaveBeenCalled();
    expect(backMock).toHaveBeenCalled();
    backMock.mockRestore();
  });

  it('fetches QR payload once and renders active QR payment screen', async () => {
    mockGet.mockImplementation((url: string) => {
      if (url.endsWith('/qr')) return Promise.resolve({ data: { qrPayload: 'QR-ACTIVE-PAYLOAD' } });
      return Promise.resolve({
        data: {
          sessionId: 'SESS-PENDING-12345678',
          invoiceId: 'INV-003',
          applicantId: 'APP-003',
          amount: 3500,
          currency: 'PHP',
          purpose: 'Tuition',
          status: 'AwaitingPayment',
          expiresAtUtc: '2026-12-31T00:00:00Z',
        },
      });
    });

    render(
      <MemoryRouter initialEntries={['/?sessionId=SESS-PENDING-12345678']}>
        <PaymentGatewayApp />
      </MemoryRouter>
    );

    expect(await screen.findByAltText(/Dynamic QR Ph Code/i)).toBeInTheDocument();
    await waitFor(() => {
      const qrCalls = mockGet.mock.calls.filter(([u]) => String(u).endsWith('/qr'));
      expect(qrCalls).toHaveLength(1);
    });
  });
});
