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

describe("Budgeting - Regression Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <BudgetingPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

  it("renders empty state and zero summary instead of hardcoded budgets when backend returns empty array", async () => {
    vi.mocked(apiClient.get).mockImplementation(async (url: string) => {
      if (url === '/finance/budgets/summary') {
        return { data: { fiscalYear: 'FY2026-2027', totalAllocated: 0, totalSpent: 0, totalRemaining: 0 } } as any;
      }
      return { data: [] } as any;
    });

    renderPage();

    await waitFor(() => {
      expect(screen.getByText(/No departmental budgets found/i)).toBeInTheDocument();
    });
    expect(screen.queryByText('CS-DEPT')).not.toBeInTheDocument();
  });

  it("surfaces inline error banner without calling window.alert when Create Budget returns 400", async () => {
    const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => {});
    vi.mocked(apiClient.get).mockImplementation(async (url: string) => {
      if (url === '/finance/budgets/summary') {
        return { data: { fiscalYear: 'FY2026-2027', totalAllocated: 0, totalSpent: 0, totalRemaining: 0 } } as any;
      }
      return { data: [] } as any;
    });
    vi.mocked(apiClient.post).mockRejectedValueOnce({
      response: { data: { code: 'Finance.DuplicateBudget', message: 'Budget already exists for CS-DEPT in FY2026-2027.' } },
    });

    renderPage();
    await waitFor(() => expect(screen.getByText(/No departmental budgets found/i)).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: /Add Department Allocation/i }));
    const heading = await screen.findByText('Add Department Budget');
    const form = heading.closest('div')!.querySelector('form')!;
    const inputs = form.querySelectorAll('input');

    fireEvent.change(inputs[0], { target: { value: 'CS-DEPT' } });
    fireEvent.change(inputs[1], { target: { value: 'Computer Science' } });
    fireEvent.change(inputs[2], { target: { value: '500000' } });
    fireEvent.submit(form);

    await waitFor(() => {
      expect(screen.getByText(/Budget already exists for CS-DEPT/i)).toBeInTheDocument();
    });
    expect(alertSpy).not.toHaveBeenCalled();
    expect(screen.getByText('Add Department Budget')).toBeInTheDocument();
    alertSpy.mockRestore();
  });
});
