import '@testing-library/jest-dom';
import React from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { MemoryRouter } from 'react-router-dom';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { apiClient } from '@university-erp/api-clients';
import { PaymentGatewayPage } from '../../../apps/finance-console/src/features/Cashier/PaymentGateway.page';

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({ user: { id: 'fin-1', roles: ['Cashier'] } }),
}));

vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

describe("Cashier - Regression Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <PaymentGatewayPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

  it("displays returned transactionId in receipt confirmation notice after processing cash payment", async () => {
    vi.mocked(apiClient.get).mockResolvedValue({
      data: [
        {
          transactionToken: 'TX-CSH-500',
          referenceId: 'STU-500',
          payerName: 'Maria Clara',
          purpose: 'Tuition Downpayment',
          amount: 3500,
          status: 'PENDING',
          issuedAt: '2026-09-01T08:00:00Z',
        },
      ],
    } as any);

    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { success: true, transactionId: 'BANK-DEP-7788', status: 'COMPLETED' },
    } as any);

    renderPage();
    await waitFor(() => expect(screen.getByText('TX-CSH-500')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: 'Process' }));
    fireEvent.click(await screen.findByRole('button', { name: /Confirm Cash Received/i }));

    await waitFor(() => {
      expect(screen.getByText(/BANK-DEP-7788/i)).toBeInTheDocument();
    });
  });

  it("renders inline error notice without calling window.alert when processPayment fails", async () => {
    const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => {});
    vi.mocked(apiClient.get).mockResolvedValue({
      data: [
        {
          transactionToken: 'TX-CSH-501',
          referenceId: 'STU-501',
          payerName: 'Jose Rizal',
          purpose: 'Tuition Fee',
          amount: 2000,
          status: 'PENDING',
          issuedAt: '2026-09-01T08:00:00Z',
        },
      ],
    } as any);

    vi.mocked(apiClient.post).mockRejectedValueOnce({
      response: { data: { message: 'Vault connection lost' } },
    });

    renderPage();
    await waitFor(() => expect(screen.getByText('TX-CSH-501')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: 'Process' }));
    fireEvent.click(await screen.findByRole('button', { name: /Confirm Cash Received/i }));

    await waitFor(() => {
      expect(screen.getByText(/Vault connection lost/i)).toBeInTheDocument();
    });
    expect(alertSpy).not.toHaveBeenCalled();
    alertSpy.mockRestore();
  });

  it("does not enable Print Official Receipt for CANCELLED transactions", async () => {
    vi.mocked(apiClient.get).mockResolvedValue({
      data: [
        {
          transactionToken: 'TX-CSH-CANC',
          referenceId: 'STU-999',
          payerName: 'Cancelled Payer',
          purpose: 'Cancelled Fee',
          amount: 1200,
          status: 'CANCELLED',
          issuedAt: '2026-09-01T08:00:00Z',
        },
      ],
    } as any);

    renderPage();

    fireEvent.click(screen.getByRole('button', { name: 'ALL' }));
    await waitFor(() => expect(screen.getByText('TX-CSH-CANC')).toBeInTheDocument());

    fireEvent.click(screen.getByText('TX-CSH-CANC'));

    await waitFor(() => {
      expect(screen.queryByRole('button', { name: /Print Official Receipt/i })).not.toBeInTheDocument();
    });
  });
});
