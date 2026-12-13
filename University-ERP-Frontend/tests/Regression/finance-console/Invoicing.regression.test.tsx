import '@testing-library/jest-dom';
import React from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { MemoryRouter } from 'react-router-dom';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { apiClient } from '@university-erp/api-clients';
import { InvoicingPage } from '../../../apps/finance-console/src/features/Invoicing/Invoicing.page';
import { invoicingApi } from '../../../apps/finance-console/src/features/Invoicing/Invoicing.api';

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({ user: { id: 'fin-1', roles: ['Finance'] } }),
}));

vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

describe("Invoicing - Regression Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <InvoicingPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

  it("propagates API errors instead of falling back to silent mock invoices", async () => {
    vi.mocked(apiClient.get).mockRejectedValueOnce(new Error('503 Service Unavailable'));

    await expect(invoicingApi.getAllInvoices()).rejects.toThrow('503 Service Unavailable');

    vi.mocked(apiClient.get).mockRejectedValueOnce(new Error('Network down'));
    renderPage();

    await waitFor(() => {
      expect(screen.getByText(/Failed to load invoices/i)).toBeInTheDocument();
    });
    expect(screen.queryByText('INV-1001')).not.toBeInTheDocument();
  });

  it("renders aligned InvoiceDto and normalizes mixed backend status casing without crashing", async () => {
    vi.mocked(apiClient.get).mockResolvedValueOnce({
      data: [
        {
          invoiceId: 'INV-LIVE-01',
          studentId: '11111111-1111-1111-1111-111111111101',
          termId: 'TERM-FALL-2026',
          amountDue: 6000,
          amountPaid: 2000,
          dueDate: '2026-10-31',
          status: 'PartiallyPaid',
          description: 'Fall Tuition',
          issuedOnUtc: '2026-09-01T00:00:00Z',
        },
        {
          invoiceId: 'INV-LIVE-02',
          studentId: '22222222-2222-2222-2222-222222222202',
          termId: 'TERM-FALL-2026',
          amountDue: 3500,
          amountPaid: 3500,
          dueDate: '2026-10-15',
          status: 'FullyPaid',
          description: 'Lab Tuition',
          issuedOnUtc: '2026-09-02T00:00:00Z',
        },
      ],
    } as any);

    renderPage();

    await waitFor(() => {
      expect(screen.getByText('INV-LIVE-01')).toBeInTheDocument();
    });

    expect(screen.getByText('$6000.00')).toBeInTheDocument();
    expect(screen.getByText('$2000.00')).toBeInTheDocument();
    expect(screen.getByText('INV-LIVE-02')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'PARTIAL' }));
    expect(screen.getByText('INV-LIVE-01')).toBeInTheDocument();
    expect(screen.queryByText('INV-LIVE-02')).not.toBeInTheDocument();
  });

  it("keeps Issue Invoice modal open and displays server error when POST /finance/invoices rejects with 400", async () => {
    vi.mocked(apiClient.get).mockResolvedValueOnce({ data: [] } as any);
    vi.mocked(apiClient.post).mockRejectedValueOnce({
      response: { data: { code: 'Finance.InvalidStudentId', message: 'A valid student GUID is required.' } },
    });

    renderPage();
    await waitFor(() => expect(screen.getByText(/No invoices found/i)).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: /Issue New Invoice/i }));
    const heading = await screen.findByText('Issue Student Invoice');
    const form = heading.closest('div')!.querySelector('form')!;
    const inputs = form.querySelectorAll('input');

    fireEvent.change(inputs[0], { target: { value: 'NOT-A-GUID' } });
    fireEvent.change(inputs[1], { target: { value: 'Tuition' } });
    fireEvent.change(inputs[2], { target: { value: '1500' } });
    fireEvent.submit(form);

    await waitFor(() => {
      expect(screen.getByText(/A valid student GUID is required\./i)).toBeInTheDocument();
    });
    expect(screen.getByText('Issue Student Invoice')).toBeInTheDocument();
  });
});
