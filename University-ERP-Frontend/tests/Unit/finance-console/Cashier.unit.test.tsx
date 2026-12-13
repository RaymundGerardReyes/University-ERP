import '@testing-library/jest-dom';
import React from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { MemoryRouter } from 'react-router-dom';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { apiClient } from '@university-erp/api-clients';
import { PaymentGatewayPage } from '../../../apps/finance-console/src/features/Cashier/PaymentGateway.page';
import { cashierTerminalApi } from '../../../apps/finance-console/src/features/Cashier/Cashier.api';

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({ user: { id: 'fin-1', roles: ['Cashier'] } }),
}));

vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

const sampleQueue = [
  {
    transactionToken: 'TX-CASH-101',
    referenceId: 'STU-001',
    payerName: 'John Doe',
    purpose: 'Over-the-counter Cash Payment',
    amount: 5000,
    status: 'PENDING',
    issuedAt: '2026-09-01T08:00:00Z',
  },
  {
    transactionToken: 'TX-CASH-102',
    referenceId: 'STU-002',
    payerName: 'Jane Smith',
    purpose: 'Tuition Settlement',
    amount: 2500,
    status: 'COMPLETED',
    issuedAt: '2026-09-01T09:00:00Z',
    completedAt: '2026-09-01T09:15:00Z',
    cashierId: 'CASHIER-01',
  },
];

describe("Cashier - Unit Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
    vi.mocked(apiClient.get).mockResolvedValue({ data: sampleQueue } as any);
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <PaymentGatewayPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

  it("renders pending queue, processes payment on Confirm Cash Received, and shows Official Receipt for completed tokens", async () => {
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { success: true, transactionId: 'TX-DEP-99', status: 'COMPLETED' },
    } as any);

    renderPage();

    await waitFor(() => {
      expect(screen.getByText('TX-CASH-101')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: 'Process' }));
    await screen.findByRole('button', { name: /Confirm Cash Received/i });
    fireEvent.click(screen.getByRole('button', { name: /Confirm Cash Received/i }));

    await waitFor(() => {
      expect(apiClient.post).toHaveBeenCalledWith(
        '/finance/cashier/process',
        expect.objectContaining({
          transactionToken: 'TX-CASH-101',
          referenceId: 'STU-001',
          amount: 5000,
        })
      );
    });

    fireEvent.click(screen.getByRole('button', { name: 'COMPLETED' }));
    await waitFor(() => expect(screen.getByText('TX-CASH-102')).toBeInTheDocument());
    fireEvent.click(screen.getByRole('button', { name: 'View' }));

    expect(screen.getByRole('button', { name: /Print Official Receipt/i })).toBeInTheDocument();
  });

  it("calls /finance/cashier/queue when getQueue is invoked", async () => {
    const queue = await cashierTerminalApi.getQueue();

    expect(apiClient.get).toHaveBeenCalledWith('/finance/cashier/queue');
    expect(queue).toHaveLength(2);
    expect(queue[0].transactionToken).toBe('TX-CASH-101');
  });

  it("calls /finance/cashier/process and returns typed response when processPayment is invoked", async () => {
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { success: true, transactionId: 'TX-DEP-99', status: 'COMPLETED' },
    } as any);

    const payload = {
      referenceId: 'STU-001',
      amount: 5000,
      transactionToken: 'TX-CASH-101',
      remarks: 'Paid at counter terminal',
    };

    const result = await cashierTerminalApi.processPayment(payload);

    expect(apiClient.post).toHaveBeenCalledWith('/finance/cashier/process', payload);
    expect(result).toEqual({ success: true, transactionId: 'TX-DEP-99', status: 'COMPLETED' });
  });
});
