import '@testing-library/jest-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { PayrollPage } from '../../../apps/finance-console/src/features/Payroll/Payroll.page';

const mockUsePayrollRecords = vi.fn();

vi.mock('../../../apps/finance-console/src/features/Payroll/Payroll.hooks', () => ({
  usePayrollRecords: (...args: any[]) => mockUsePayrollRecords(...args),
  useGeneratePayslip: () => ({ mutateAsync: vi.fn(), isPending: false }),
}));

describe('PayrollPage Live Wiring - Regression', () => {
  beforeEach(() => {
    mockUsePayrollRecords.mockReset();
  });

  it('renders live backend id records and computes KPI totals dynamically', () => {
    mockUsePayrollRecords.mockReturnValue({
      isLoading: false,
      data: [
        {
          id: 'PAY-LIVE-001',
          employeeId: 'EMP-1',
          employeeName: 'Dr. Grace Hopper',
          department: 'CS',
          basicSalary: 9000,
          netPay: 8500,
          status: 'COMPUTED',
        },
        {
          id: 'PAY-LIVE-002',
          employeeId: 'EMP-2',
          employeeName: 'Dr. Katherine Johnson',
          department: 'Math',
          basicSalary: 8000,
          netPay: 7500,
          status: 'DISBURSED',
        },
      ],
    });

    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <PayrollPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

    expect(screen.getByText('PAY-LIVE-001')).toBeInTheDocument();
    expect(screen.getByText('Dr. Grace Hopper')).toBeInTheDocument();
    expect(screen.getByText('$16,000')).toBeInTheDocument();
    expect(screen.getByText('2')).toBeInTheDocument();
    expect(screen.queryByText('Dr. Alan Turing')).not.toBeInTheDocument();
  });

  it('shows empty state with zero KPIs instead of hardcoded mock employees when DB is empty', () => {
    mockUsePayrollRecords.mockReturnValue({ isLoading: false, data: [] });

    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <PayrollPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

    expect(screen.getByText('No Payroll Records')).toBeInTheDocument();
    expect(screen.getByText('$0')).toBeInTheDocument();
    expect(screen.getByText('0')).toBeInTheDocument();
    expect(screen.queryByText('Dr. Alan Turing')).not.toBeInTheDocument();
    expect(screen.queryByText('$2,840,000')).not.toBeInTheDocument();
  });
});
