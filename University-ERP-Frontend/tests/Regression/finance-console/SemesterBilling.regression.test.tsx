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

describe("SemesterBilling - Regression Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <SemesterBillingPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

  it("surfaces inline error when finalizeAssessment rejects with 400 or 404", async () => {
    vi.mocked(apiClient.get).mockResolvedValueOnce({
      data: [
        {
          assessmentId: 'ASS-99998888',
          studentId: '11111111-1111-1111-1111-111111111101',
          termId: 'TERM-FALL-2026',
          totalAssessed: 4500,
          breakdown: [],
          status: 'DRAFT',
          assessedAtUtc: '2026-09-01T00:00:00Z',
        },
      ],
    } as any);

    vi.mocked(apiClient.post).mockRejectedValueOnce({
      response: { data: { code: 'Finance.AlreadyFinalized', message: 'Assessment has already been finalized.' } },
    });

    renderPage();

    await waitFor(() => {
      expect(screen.getByText('11111111-1111-1111-1111-111111111101')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Finalize & Invoice/i }));

    await waitFor(() => {
      expect(screen.getByText(/Assessment has already been finalized\./i)).toBeInTheDocument();
    });
  });
});
