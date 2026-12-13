import '@testing-library/jest-dom';
import React from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { MemoryRouter } from 'react-router-dom';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { apiClient } from '@university-erp/api-clients';
import { BudgetingPage } from '../../../apps/finance-console/src/features/Budgeting/Budgeting.page';

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({ user: { id: 'fin-1', roles: ['Finance'] } }),
}));

vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

const sampleBudgets = [
  {
    budgetId: 'BDG-001',
    departmentCode: 'CS-DEPT',
    departmentName: 'Computer Science & IT',
    fiscalYear: 'FY2026-2027',
    allocatedAmount: 5000000,
    spentAmount: 1000000,
    remainingAmount: 4000000,
    status: 'ON_TRACK',
    lineItems: [
      { id: 'li-1', category: 'Cloud Licenses', allocated: 1200000, spent: 400000, remaining: 800000 },
    ],
  },
];

const sampleSummary = {
  fiscalYear: 'FY2026-2027',
  totalAllocated: 5000000,
  totalSpent: 1000000,
  totalRemaining: 4000000,
};

describe("Budgeting - Unit Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
    vi.mocked(apiClient.get).mockImplementation(async (url: string) => {
      if (url === '/finance/budgets/summary') return { data: sampleSummary } as any;
      return { data: sampleBudgets } as any;
    });
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <BudgetingPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

  it("renders department budgets, summary KPIs, and opens line-item inspector on selection", async () => {
    renderPage();

    await waitFor(() => {
      expect(screen.getByText('CS-DEPT')).toBeInTheDocument();
    });

    expect(screen.getByText('Computer Science & IT')).toBeInTheDocument();
    expect(screen.getByText(/5,000,000\.00/)).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Inspect' }));

    await waitFor(() => {
      expect(screen.getByText('Cloud Licenses')).toBeInTheDocument();
    });
  });

  it("submits Add Department Budget modal to POST /finance/budgets", async () => {
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: {
        budgetId: 'BDG-002',
        departmentCode: 'BIO-DEPT',
        departmentName: 'Biological Sciences',
        fiscalYear: 'FY2026-2027',
        allocatedAmount: 2500000,
        spentAmount: 0,
        remainingAmount: 2500000,
        status: 'ON_TRACK',
        lineItems: [],
      },
    } as any);

    renderPage();
    await waitFor(() => expect(screen.getByText('CS-DEPT')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: /Add Department Allocation/i }));
    const heading = await screen.findByText('Add Department Budget');
    const form = heading.closest('div')!.querySelector('form')!;
    const inputs = form.querySelectorAll('input');

    fireEvent.change(inputs[0], { target: { value: 'BIO-DEPT' } });
    fireEvent.change(inputs[1], { target: { value: 'Biological Sciences' } });
    fireEvent.change(inputs[2], { target: { value: '2500000' } });
    fireEvent.submit(form);

    await waitFor(() => {
      expect(apiClient.post).toHaveBeenCalledWith(
        '/finance/budgets',
        expect.objectContaining({
          departmentCode: 'BIO-DEPT',
          departmentName: 'Biological Sciences',
          fiscalYear: 'FY2026-2027',
          allocatedAmount: 2500000,
        })
      );
    });
  });
});
