import React from 'react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';

const { mockGetGradebook, mockSubmitGrades } = vi.hoisted(() => ({
  mockGetGradebook: vi.fn(),
  mockSubmitGrades: vi.fn(),
}));

vi.mock('@university-erp/api-clients', () => ({
  assessmentApi: {
    getGradebook: (...args: any[]) => mockGetGradebook(...args),
    submitGrades: (...args: any[]) => mockSubmitGrades(...args),
  },
}));

vi.mock('@university-erp/ui-kit', () => ({
  Badge: ({ children }: any) => <span>{children}</span>,
  Button: ({ children, onClick, disabled }: any) => <button onClick={onClick} disabled={disabled}>{children}</button>,
  Card: ({ children }: any) => <div>{children}</div>,
  PageHeader: ({ title, subtitle }: any) => <div><h1>{title}</h1><p>{subtitle}</p></div>,
  Table: ({ children }: any) => <table>{children}</table>,
}));

import { AssessmentsPage } from '../../../apps/faculty-portal/src/features/Assessments/Assessments.page';

describe('Faculty Assessments Gradebook Workflow #4 Regression', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    vi.spyOn(window, 'alert').mockImplementation(() => {});
  });

  it('shows guidance state instead of crash when /assessments is opened without :sectionId', () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    render(
      <QueryClientProvider client={qc}>
        <MemoryRouter initialEntries={['/assessments']}>
          <Routes>
            <Route path="/assessments" element={<AssessmentsPage />} />
          </Routes>
        </MemoryRouter>
      </QueryClientProvider>
    );

    expect(screen.getByText(/Select a Section from Teaching Workspace/i)).toBeInTheDocument();
    expect(mockGetGradebook).not.toHaveBeenCalled();
  });

  it('submits merged prelim/midterm/final grade payload for /assessments/:sectionId', async () => {
    mockGetGradebook.mockResolvedValue([
      { studentId: 'STU-2026-WF4', studentName: 'Ada Lovelace', prelim: 3.5, midterm: 3.7, final: null, status: 'Pending' },
    ]);
    mockSubmitGrades.mockResolvedValue(true);

    const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    render(
      <QueryClientProvider client={qc}>
        <MemoryRouter initialEntries={['/assessments/SEC-CS301-A']}>
          <Routes>
            <Route path="/assessments/:sectionId" element={<AssessmentsPage />} />
          </Routes>
        </MemoryRouter>
      </QueryClientProvider>
    );

    expect(await screen.findByText('Ada Lovelace')).toBeInTheDocument();
    const inputs = screen.getAllByRole('spinbutton');
    fireEvent.change(inputs[2], { target: { value: '3.9' } });

    const submitBtn = screen.getByRole('button', { name: /submit/i });
    fireEvent.click(submitBtn);

    await waitFor(() => {
      expect(mockSubmitGrades).toHaveBeenCalledWith('SEC-CS301-A', {
        'STU-2026-WF4': { prelim: 3.5, midterm: 3.7, final: '3.9' },
      });
    });
  });
});
