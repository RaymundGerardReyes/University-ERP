import React from 'react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, waitFor } from '@testing-library/react';
import { apiClient } from '../../../libs/api-clients/apiClient';
import { registrarCurriculumApi } from '../../../libs/api-clients/academic/registrarCurriculumApi';

const { mockUseSoa } = vi.hoisted(() => ({
  mockUseSoa: vi.fn(),
}));

vi.mock('../../../apps/finance-console/src/features/StudentBilling/StatementOfAccount.hooks', () => ({
  useStatementOfAccount: (studentId: string) => mockUseSoa(studentId),
}));

vi.mock('@university-erp/ui-kit', () => ({
  PageHeader: ({ title }: any) => <h1>{title}</h1>,
  Card: ({ children }: any) => <div>{children}</div>,
  Table: ({ children }: any) => <table>{children}</table>,
  Button: ({ children, onClick }: any) => <button onClick={onClick}>{children}</button>,
  Badge: ({ children }: any) => <span>{children}</span>,
  Modal: ({ isOpen, children }: any) => (isOpen ? <div>{children}</div> : null),
  FormInput: () => <input />,
}));

import { StatementOfAccountPage } from '../../../apps/finance-console/src/features/StudentBilling/StatementOfAccount.page';

describe('Wave 3A Finance SOA & Curriculum DTO Regressions', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    mockUseSoa.mockReset();
  });

  it('StatementOfAccountPage never mounts with hardcoded stud-001 and auto-selects first summary studentId', async () => {
    const validGuid = '11111111-2222-3333-4444-555555555555';
    mockUseSoa.mockReturnValue({
      summaries: [
        {
          studentId: validGuid,
          studentNumber: '2026-11111',
          studentName: 'Student One',
          program: 'BSCS',
          yearLevel: 2,
          totalAssessed: 10000,
          totalDiscount: 0,
          totalPaid: 4000,
          currentBalance: 6000,
          clearanceStatus: 'HOLD',
          lastPaymentDate: '2026-12-01',
        },
      ],
      activeStatement: null,
      isLoading: false,
      isDetailLoading: false,
      postAdjustment: vi.fn(),
      isAdjusting: false,
    });

    render(<StatementOfAccountPage />);

    expect(mockUseSoa.mock.calls.some(([id]) => id === 'stud-001')).toBe(false);
    await waitFor(() => {
      expect(mockUseSoa).toHaveBeenCalledWith(validGuid);
    });
  });

  it('registrarCurriculumApi normalizes courseId/ruleId and unwraps Result<bool> responses', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValueOnce({
      data: [
        {
          courseId: 'CS-101',
          code: 'CS-101',
          title: 'Intro to CS',
          units: 3,
          department: 'CS',
          status: 'Active',
          description: 'Core',
          prerequisites: [{ ruleId: 'RULE-1', requiredCourseCode: 'MATH-100', minimumGrade: '2.0', isEnforced: true }],
        },
      ],
    } as any);

    const catalog = await registrarCurriculumApi.getSubjectCatalog();
    expect(catalog[0].id).toBe('CS-101');
    expect(catalog[0].prerequisites?.[0].id).toBe('RULE-1');

    const postSpy = vi.spyOn(apiClient, 'post').mockResolvedValueOnce({
      data: { isSuccess: true, value: true },
    } as any);

    const updated = await registrarCurriculumApi.updateMasterData('CS-101', {
      title: 'Intro to Computing',
      units: 3,
      status: 'Active',
      description: 'Updated',
    });

    expect(updated).toBe(true);
    expect(postSpy).toHaveBeenCalledWith('/academic/registrar/curriculum/catalog/CS-101', {
      courseId: 'CS-101',
      title: 'Intro to Computing',
      units: 3,
      status: 'Active',
      description: 'Updated',
    });
  });
});
