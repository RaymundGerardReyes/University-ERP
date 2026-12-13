import '@testing-library/jest-dom';
import React from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { MemoryRouter } from 'react-router-dom';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { apiClient } from '@university-erp/api-clients';
import { SemesterBillingPage } from '../../../apps/finance-console/src/features/SemesterBilling/SemesterBilling.page';

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({ user: { id: 'fin-1', roles: ['Finance'] } }),
}));

vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

const sampleAssessments = [
  {
    assessmentId: 'ASS-11112222',
    studentId: '11111111-1111-1111-1111-111111111101',
    termId: 'TERM-FALL-2026',
    totalAssessed: 3500,
    breakdown: [{ category: 'Base Tuition Fee', amount: 3500 }],
    status: 'DRAFT',
    assessedAtUtc: '2026-09-01T00:00:00Z',
  },
  {
    assessmentId: 'ASS-33334444',
    studentId: '22222222-2222-2222-2222-222222222202',
    termId: 'TERM-FALL-2026',
    totalAssessed: 4200,
    breakdown: [{ category: 'Base Tuition Fee', amount: 4200 }],
    status: 'FINALIZED',
    assessedAtUtc: '2026-09-02T00:00:00Z',
  },
];

describe("SemesterBillingPage - Unit Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
    vi.mocked(apiClient.get).mockResolvedValue({ data: sampleAssessments } as any);
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <SemesterBillingPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

  it("renders assessments, disables already finalized rows, and dispatches finalize endpoint for DRAFT rows", async () => {
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: {
        invoiceId: 'INV-11112222',
        studentId: '11111111-1111-1111-1111-111111111101',
        termId: 'TERM-FALL-2026',
        amountDue: 3500,
        amountPaid: 0,
        dueDate: '2026-10-01',
        status: 'UNPAID',
      },
    } as any);

    renderPage();

    await waitFor(() => {
      expect(screen.getByText('11111111-1111-1111-1111-111111111101')).toBeInTheDocument();
    });

    expect(screen.getByText('$3500.00')).toBeInTheDocument();
    expect(screen.getByText('DRAFT')).toBeInTheDocument();
    expect(screen.getByText('FINALIZED')).toBeInTheDocument();

    const finalizeButtons = screen.getAllByRole('button', { name: /Finalize & Invoice/i });
    expect(finalizeButtons).toHaveLength(2);
    expect(finalizeButtons[0]).not.toBeDisabled();
    expect(finalizeButtons[1]).toBeDisabled();

    fireEvent.click(finalizeButtons[0]);

    await waitFor(() => {
      expect(apiClient.post).toHaveBeenCalledWith(
        '/finance/semester-billing/assessments/ASS-11112222/finalize'
      );
    });
  });
});
