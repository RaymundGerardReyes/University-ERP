import React from 'react';
import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';

const { mockUseAuth, mockAdmissionsApi } = vi.hoisted(() => ({
  mockUseAuth: vi.fn(),
  mockAdmissionsApi: {
    verifyDocumentsAndForward: vi.fn(),
    completeInterview: vi.fn(),
    recommendApplication: vi.fn(),
    endorseApplication: vi.fn(),
    activateEnrollment: vi.fn(),
  },
}));

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => mockUseAuth(),
}));

vi.mock('@university-erp/api-clients', () => ({
  admissionsApi: mockAdmissionsApi,
}));

vi.mock('@university-erp/core-logger', () => ({
  createLogger: () => ({ info: vi.fn(), error: vi.fn(), debug: vi.fn(), warn: vi.fn() }),
}));

import { AuthGuard } from '../../../libs/shell-kit/AuthGuard';
import { AdmissionWorkflow } from '../../../libs/workflow-sdk/src/AdmissionWorkflow';

describe('Wave 2A Security & Workflow Regressions', () => {
  const originalLocation = window.location;

  beforeEach(() => {
    vi.clearAllMocks();
  });

  afterEach(() => {
    Object.defineProperty(window, 'location', { value: originalLocation, writable: true });
  });

  it('AuthGuard blocks Applicant role with 403 on student-portal hostname and allows Student role', () => {
    Object.defineProperty(window, 'location', {
      value: { ...originalLocation, origin: 'http://student.university.local', hostname: 'student.university.local', pathname: '/dashboard' },
      writable: true,
    });

    mockUseAuth.mockReturnValue({ isAuthenticated: true, user: { roles: ['Applicant'] } });
    const { rerender } = render(
      <MemoryRouter>
        <AuthGuard><div>Student Protected Content</div></AuthGuard>
      </MemoryRouter>
    );
    expect(screen.getByText(/403 Forbidden/i)).toBeInTheDocument();
    expect(screen.queryByText(/Student Protected Content/i)).not.toBeInTheDocument();

    mockUseAuth.mockReturnValue({ isAuthenticated: true, user: { roles: ['Student'] } });
    rerender(
      <MemoryRouter>
        <AuthGuard><div>Student Protected Content</div></AuthGuard>
      </MemoryRouter>
    );
    expect(screen.getByText(/Student Protected Content/i)).toBeInTheDocument();
  });

  it('AdmissionWorkflow dispatches real admissionsApi calls for all 5 stages (zero Promise.resolve no-ops)', async () => {
    mockAdmissionsApi.verifyDocumentsAndForward.mockResolvedValue({ ok: 1 });
    mockAdmissionsApi.completeInterview.mockResolvedValue({ ok: 2 });
    mockAdmissionsApi.recommendApplication.mockResolvedValue({ ok: 3 });
    mockAdmissionsApi.endorseApplication.mockResolvedValue({ ok: 4 });
    mockAdmissionsApi.activateEnrollment.mockResolvedValue({ ok: 5 });

    await AdmissionWorkflow.advance('APP-1', 'DocumentVerification');
    await AdmissionWorkflow.advance('APP-1', 'InterviewCompletion', 'Strong candidate');
    await AdmissionWorkflow.advance('APP-1', 'ChairpersonRecommendation', 'Endorse for BSCS');
    await AdmissionWorkflow.advance('APP-1', 'DeanEndorsement');
    await AdmissionWorkflow.advance('APP-1', 'RegistrarEnrollment');

    expect(mockAdmissionsApi.verifyDocumentsAndForward).toHaveBeenCalledWith('APP-1');
    expect(mockAdmissionsApi.completeInterview).toHaveBeenCalledWith('APP-1', 'Strong candidate');
    expect(mockAdmissionsApi.recommendApplication).toHaveBeenCalledWith('APP-1', 'Endorse for BSCS');
    expect(mockAdmissionsApi.endorseApplication).toHaveBeenCalledWith('APP-1');
    expect(mockAdmissionsApi.activateEnrollment).toHaveBeenCalledWith('APP-1');
  });
});
