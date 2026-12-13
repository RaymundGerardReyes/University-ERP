import '@testing-library/jest-dom';
import React from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { MemoryRouter } from 'react-router-dom';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { apiClient } from '@university-erp/api-clients';
import { ScholarshipGrantsPage } from '../../../apps/finance-console/src/features/StudentBilling/ScholarshipGrants.page';
import { scholarshipApi } from '../../../apps/finance-console/src/features/StudentBilling/Scholarships.api';

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({ user: { id: 'fin-1', roles: ['ROLE_FINANCE_ADMIN'] } }),
}));

vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

const sampleSchemes = [
  {
    id: 'sch-scheme-1',
    name: "Dean's Partial Merit Scholarship",
    type: 'INSTITUTIONAL',
    discountType: 'PERCENTAGE',
    value: 50,
    minGpaRequired: 3.5,
    sponsor: 'Academic Affairs',
  },
];

const sampleApplications = [
  {
    id: 'app-1001',
    studentId: '11111111-1111-1111-1111-111111111101',
    studentNumber: '2026-0001',
    studentName: 'Ada Lovelace',
    program: 'BS Computer Science',
    yearLevel: 3,
    schemeId: 'sch-scheme-1',
    schemeName: "Dean's Partial Merit Scholarship",
    sponsor: 'Academic Affairs',
    discountType: 'PERCENTAGE',
    discountValue: 50,
    appliedDiscountAmount: 0,
    gpa: 3.85,
    enrolledUnits: 21,
    tuitionFeeTotal: 40000,
    status: 'SUBMITTED',
    submittedDate: '2026-09-01',
  },
];

describe("ScholarshipGrantsPage - Unit Testing", () => {
  let queryClient: QueryClient;

  beforeEach(() => {
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    vi.clearAllMocks();
    vi.mocked(apiClient.get).mockImplementation(async (url: string) => {
      if (url === '/finance/scholarships/schemes') return { data: sampleSchemes } as any;
      if (url === '/finance/scholarships/applications') return { data: sampleApplications } as any;
      return { data: [] } as any;
    });
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <ScholarshipGrantsPage />
        </MemoryRouter>
      </QueryClientProvider>
    );

  it("renders scholarship applications and approves grant via /applications/:id/approve", async () => {
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { ...sampleApplications[0], status: 'APPROVED', appliedDiscountAmount: 20000 },
    } as any);

    renderPage();

    await waitFor(() => {
      expect(screen.getAllByText('Ada Lovelace').length).toBeGreaterThan(0);
    });

    expect(screen.getAllByText('3.85').length).toBeGreaterThan(0);

    fireEvent.click(screen.getByRole('button', { name: /Approve & Grant/i }));
    await screen.findByText('Approve Scholarship Grant');
    fireEvent.click(screen.getByRole('button', { name: /Confirm Grant Approval/i }));

    await waitFor(() => {
      expect(apiClient.post).toHaveBeenCalledWith(
        '/finance/scholarships/applications/app-1001/approve',
        { approvedDiscountAmount: 20000 }
      );
    });
  });

  it("rejects application with reason via /applications/:id/reject", async () => {
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { ...sampleApplications[0], status: 'REJECTED' },
    } as any);

    renderPage();
    await waitFor(() => expect(screen.getAllByText('Ada Lovelace').length).toBeGreaterThan(0));

    fireEvent.click(screen.getByRole('button', { name: /^Reject$/i }));
    await screen.findByText('Deny Scholarship Application');
    const reasonInput = screen.getByPlaceholderText(/GPA requirement/i);
    fireEvent.change(reasonInput, { target: { value: 'Missing transcript verification' } });
    fireEvent.click(screen.getByRole('button', { name: /Confirm Rejection/i }));

    await waitFor(() => {
      expect(apiClient.post).toHaveBeenCalledWith(
        '/finance/scholarships/applications/app-1001/reject',
        { reason: 'Missing transcript verification' }
      );
    });
  });

  it("sends grantType matching backend ApplyGrantRequest when calling applyGrantToLedger", async () => {
    vi.mocked(apiClient.post).mockResolvedValueOnce({ data: { success: true } } as any);

    await scholarshipApi.applyGrantToLedger({
      grantId: 'sch-scheme-1',
      studentId: '11111111-1111-1111-1111-111111111101',
      amount: 5000,
      grantType: 'MERIT',
    });

    expect(apiClient.post).toHaveBeenCalledWith('/finance/scholarships/sch-scheme-1/apply', {
      grantId: 'sch-scheme-1',
      studentId: '11111111-1111-1111-1111-111111111101',
      amount: 5000,
      grantType: 'MERIT',
    });
  });
});
