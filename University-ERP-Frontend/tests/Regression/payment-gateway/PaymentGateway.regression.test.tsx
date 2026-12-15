import React from 'react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';

const { mockValidateSession, mockGetDynamicQR } = vi.hoisted(() => ({
  mockValidateSession: vi.fn(),
  mockGetDynamicQR: vi.fn(),
}));

vi.mock('@university-erp/api-clients', () => ({
  financePaymentSessionApi: {
    validateSession: mockValidateSession,
    getDynamicQR: mockGetDynamicQR,
  },
}));

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({
    isAuthenticated: true,
    user: { id: 'u1', name: 'John Applicant', email: 'john@university.edu', roles: ['Applicant'] },
    logout: vi.fn(),
  }),
}));

import App from '../../../apps/payment-gateway/src/App';

describe('Track A Payment Gateway Security & Local QR Regressions', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('renders local SVG QR without leaking payload to api.qrserver.com', async () => {
    mockValidateSession.mockResolvedValue({
      sessionId: 'sess-1234567890abcdef',
      invoiceId: 'INV-100',
      applicantId: 'APP-100',
      amount: 1500,
      currency: 'PHP',
      purpose: 'Application Fee',
      status: 'AwaitingPayment',
      expiresAtUtc: new Date(Date.now() + 600000).toISOString(),
      returnUrl: 'https://applicant.university.edu/payment-return',
    });
    mockGetDynamicQR.mockResolvedValue({ qrPayload: '00020101021226540014PH.LOCAL.QR' });

    render(
      <MemoryRouter initialEntries={['/?sessionId=sess-1234567890abcdef']}>
        <App />
      </MemoryRouter>
    );

    const qrSvg = await screen.findByRole('img', { name: /Dynamic QR Ph Code/i });
    expect(qrSvg.tagName.toLowerCase()).toBe('svg');
    expect(document.body.innerHTML).not.toContain('api.qrserver.com');
  });

  it('surfaces QR generation failure inline via role=alert', async () => {
    mockValidateSession.mockResolvedValue({
      sessionId: 'sess-err',
      invoiceId: 'INV-101',
      applicantId: 'APP-101',
      amount: 1500,
      currency: 'PHP',
      purpose: 'Application Fee',
      status: 'AwaitingPayment',
      expiresAtUtc: new Date(Date.now() + 600000).toISOString(),
    });
    mockGetDynamicQR.mockRejectedValue(new Error('Bank QR endpoint timed out'));

    render(
      <MemoryRouter initialEntries={['/?sessionId=sess-err']}>
        <App />
      </MemoryRouter>
    );

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Bank QR endpoint timed out');
    });
  });
});
