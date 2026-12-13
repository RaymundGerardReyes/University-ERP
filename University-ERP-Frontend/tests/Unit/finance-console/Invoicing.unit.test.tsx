import '@testing-library/jest-dom';
import React from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { MemoryRouter } from 'react-router-dom';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { apiClient } from '@university-erp/api-clients';
import { InvoicingPage } from '../../../apps/finance-console/src/features/Invoicing/Invoicing.page';

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({ user: { id: 'fin-1', roles: ['Finance'] } }),
}));

vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

const sampleInvoices = [
  {
    invoiceId: 'INV-1001',
    studentId: '11111111-1111-1111-1111-111111111101',
    termId: 'TERM-FALL-2026',
    amountDue: 4500,
    amountPaid: 0,
    dueDate: '2026-10-31',
    status: 'UNPAID',
    description: 'Fall 2026 Tuition',
    issuedOnUtc: '2026-09-01T00:00:00Z',
  },
  {
    invoiceId: 'INV-1002',
    studentId: '22222222-2222-2222-2222-222222222202',
    termId: 'TERM-FALL-2026',
    amountDue: 3000,
    amountPaid: 1000,
    dueDate: '2026-10-31',
    status: 'PARTIAL',
    description: 'Lab & Tuition',
    issuedOnUtc: '2026-09-02T00:00:00Z',
  },
  {
    invoiceId: 'INV-1003',
    studentId: '33333333-3333-3333-3333-333333333303',
    termId: 'TERM-FALL-2026',
    amountDue: 2000,
    amountPaid: 2000,
    dueDate: '2026-10-15',
    status: 'PAID',
    description: 'Matriculation Fee',
    issuedOnUtc: '2026-09-03T00:00:00Z',
  },
];

describe("Invoicing - Unit Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
    vi.mocked(apiClient.get).mockResolvedValue({ data: sampleInvoices } as any);
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <InvoicingPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

  it("renders aligned InvoiceDto rows, KPI totals, and filters by status and search term", async () => {
    renderPage();

    await waitFor(() => {
      expect(screen.getByText('INV-1001')).toBeInTheDocument();
    });

    expect(screen.getByText('INV-1002')).toBeInTheDocument();
    expect(screen.getByText('INV-1003')).toBeInTheDocument();
    expect(screen.getByText('$4500.00')).toBeInTheDocument();
    expect(screen.getByText('$1000.00')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'PARTIAL' }));
    expect(screen.queryByText('INV-1001')).not.toBeInTheDocument();
    expect(screen.getByText('INV-1002')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'ALL' }));
    const searchInput = screen.getByPlaceholderText(/Search by Student ID or Invoice ID/i);
    fireEvent.change(searchInput, { target: { value: 'INV-1003' } });
    expect(screen.queryByText('INV-1001')).not.toBeInTheDocument();
    expect(screen.getByText('INV-1003')).toBeInTheDocument();
  });

  it("submits Issue Student Invoice modal to /finance/invoices with typed payload", async () => {
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { invoiceId: 'INV-NEW-1', status: 'UNPAID' },
    } as any);

    renderPage();
    await waitFor(() => expect(screen.getByText('INV-1001')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: /Issue New Invoice/i }));
    const heading = await screen.findByText('Issue Student Invoice');
    const form = heading.closest('div')!.querySelector('form')!;
    const inputs = form.querySelectorAll('input');

    const studentGuid = '44444444-4444-4444-4444-444444444404';
    fireEvent.change(inputs[0], { target: { value: studentGuid } });
    fireEvent.change(inputs[1], { target: { value: 'Laboratory Equipment Fee' } });
    fireEvent.change(inputs[2], { target: { value: '1250' } });
    fireEvent.submit(form);

    await waitFor(() => {
      expect(apiClient.post).toHaveBeenCalledWith(
        '/finance/invoices',
        expect.objectContaining({
          studentId: studentGuid,
          description: 'Laboratory Equipment Fee',
          amount: 1250,
        })
      );
    });
  });
});
