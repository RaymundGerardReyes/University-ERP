import '@testing-library/jest-dom';
import React from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { MemoryRouter } from 'react-router-dom';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { apiClient } from '@university-erp/api-clients';
import { ScholarshipGrantsPage } from '../../../apps/finance-console/src/features/StudentBilling/ScholarshipGrants.page';
import { StudentBillingPage } from '../../../apps/finance-console/src/features/StudentBilling/StudentBilling.page';
import { StatementOfAccountPage } from '../../../apps/finance-console/src/features/StudentBilling/StatementOfAccount.page';

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({ user: { id: 'fin-1', roles: ['ROLE_FINANCE_ADMIN'] } }),
}));

vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

describe("StudentBilling & Scholarships - Regression Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
  });

  it("normalizes StudentBilling status badges for FullyPaid, PartiallyPaid, and Unpaid backend strings", async () => {
    vi.mocked(apiClient.get).mockResolvedValueOnce({
      data: [
        {
          id: 'bill-1',
          studentId: '11111111-1111-1111-1111-111111111101',
          totalAmount: 3000,
          paidAmount: 3000,
          outstandingBalance: 0,
          description: 'Full Payment',
          status: 'FullyPaid',
          issuedOnUtc: '2026-09-01T00:00:00Z',
        },
        {
          id: 'bill-2',
          studentId: '22222222-2222-2222-2222-222222222202',
          totalAmount: 3000,
          paidAmount: 1000,
          outstandingBalance: 2000,
          description: 'Partial Payment',
          status: 'PartiallyPaid',
          issuedOnUtc: '2026-09-01T00:00:00Z',
        },
        {
          id: 'bill-3',
          studentId: '33333333-3333-3333-3333-333333333303',
          totalAmount: 3000,
          paidAmount: 0,
          outstandingBalance: 3000,
          description: 'Unpaid Tuition',
          status: 'Unpaid',
          issuedOnUtc: '2026-09-01T00:00:00Z',
        },
      ],
    } as any);

    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <StudentBillingPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

    await waitFor(() => {
      expect(screen.getByText('FullyPaid')).toBeInTheDocument();
    });

    expect(screen.getByText('FullyPaid')).toHaveClass('badge-success');
    expect(screen.getByText('PartiallyPaid')).toHaveClass('badge-warning');
    expect(screen.getByText('Unpaid')).toHaveClass('badge-danger');
  });

  it("surfaces inline 400/404 rejection errors on ScholarshipGrantsPage without crashing on nullish numbers", async () => {
    vi.mocked(apiClient.get).mockImplementation(async (url: string) => {
      if (url === '/finance/scholarships/schemes') return { data: [] } as any;
      return {
        data: [
          {
            id: 'app-err-1',
            studentId: '11111111-1111-1111-1111-111111111101',
            studentNumber: '2026-0001',
            studentName: 'Grace Hopper',
            program: 'BS Computer Science',
            yearLevel: 4,
            schemeId: 'sch-scheme-1',
            schemeName: 'Merit Grant',
            sponsor: 'Endowment',
            discountType: 'FIXED_AMOUNT',
            discountValue: 10000,
            appliedDiscountAmount: 0,
            gpa: 3.9,
            enrolledUnits: 18,
            tuitionFeeTotal: 15000,
            status: 'SUBMITTED',
            submittedDate: '2026-09-01',
          },
        ],
      } as any;
    });

    vi.mocked(apiClient.post).mockRejectedValueOnce({
      response: { data: { code: 'Finance.InvalidDeduction', message: 'Approved discount exceeds tuition total.' } },
    });

    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <ScholarshipGrantsPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

    await waitFor(() => expect(screen.getAllByText('Grace Hopper').length).toBeGreaterThan(0));

    fireEvent.click(screen.getByRole('button', { name: /Approve & Grant/i }));
    await screen.findByText('Approve Scholarship Grant');
    fireEvent.click(screen.getByRole('button', { name: /Confirm Grant Approval/i }));

    await waitFor(() => {
      expect(screen.getByText(/Approved discount exceeds tuition total\./i)).toBeInTheDocument();
    });
  });

  it("surfaces inline error banner inside StatementOfAccount adjustment modal when postAdjustment rejects", async () => {
    const studentId = '11111111-1111-1111-1111-111111111101';
    vi.mocked(apiClient.get).mockImplementation(async (url: string) => {
      if (url === '/finance/statements/summaries') {
        return {
          data: [
            {
              studentId,
              studentNumber: '2026-0001',
              studentName: 'Alan Turing',
              program: 'BSCS',
              yearLevel: 3,
              totalAssessed: 10000,
              totalDiscount: 0,
              totalPaid: 2000,
              currentBalance: 8000,
              clearanceStatus: 'HOLD',
            },
          ],
        } as any;
      }
      return {
        data: {
          student: {
            studentId,
            studentNumber: '2026-0001',
            studentName: 'Alan Turing',
            program: 'BSCS',
            yearLevel: 3,
            totalAssessed: 10000,
            totalDiscount: 0,
            totalPaid: 2000,
            currentBalance: 8000,
            clearanceStatus: 'HOLD',
          },
          ledger: [],
          paymentSchedules: [],
        },
      } as any;
    });

    vi.mocked(apiClient.post).mockRejectedValueOnce({
      response: { data: { message: 'Credit adjustment exceeds remaining balance.' } },
    });

    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <StatementOfAccountPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

    await waitFor(() => expect(screen.getAllByText('Alan Turing').length).toBeGreaterThan(0));

    fireEvent.click(screen.getByRole('button', { name: /Post Manual Adjustment/i }));
    await screen.findByText('Post Manual Ledger Adjustment');

    fireEvent.change(screen.getByPlaceholderText('e.g. 1500'), { target: { value: '50000' } });
    fireEvent.change(screen.getByPlaceholderText(/Approved Dean Waiver/i), { target: { value: 'Excess waiver' } });
    fireEvent.click(screen.getByRole('button', { name: /Post Adjustment to Ledger/i }));

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent(/Credit adjustment exceeds remaining balance\./i);
    });
  });
});
