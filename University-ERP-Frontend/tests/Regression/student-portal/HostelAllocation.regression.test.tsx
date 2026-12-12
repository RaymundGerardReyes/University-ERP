import React from 'react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen } from '@testing-library/react';

const { mockUseAuth, mockUseHostelAllocation } = vi.hoisted(() => ({
  mockUseAuth: vi.fn(),
  mockUseHostelAllocation: vi.fn(),
}));

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => mockUseAuth(),
}));

vi.mock('../../../apps/student-portal/src/features/HostelAllocation/HostelAllocation.hooks', () => ({
  useHostelAllocation: (studentId?: string) => mockUseHostelAllocation(studentId),
}));

vi.mock('@university-erp/ui-kit', () => ({
  Badge: ({ children }: any) => <span>{children}</span>,
  Card: ({ children }: any) => <div>{children}</div>,
  PageHeader: ({ title }: any) => <h1>{title}</h1>,
}));

import { HostelAllocationPage } from '../../../apps/student-portal/src/features/HostelAllocation/HostelAllocation.page';

describe('Student Portal HostelAllocation Regression', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('passes authenticated studentId into useHostelAllocation instead of leaving query permanently disabled', () => {
    mockUseAuth.mockReturnValue({ user: { id: 'STU-2026-HOSTEL-1' } });
    mockUseHostelAllocation.mockReturnValue({
      data: {
        hostelName: 'Euler Hall',
        roomNumber: '305-A',
        roomType: 'Double',
        status: 'Allocated',
        roommates: ['Ada Lovelace'],
      },
      isLoading: false,
      isError: false,
    });

    render(<HostelAllocationPage />);

    expect(mockUseHostelAllocation).toHaveBeenCalledWith('STU-2026-HOSTEL-1');
    expect(screen.getByText('Euler Hall')).toBeInTheDocument();
    expect(screen.getByText('305-A')).toBeInTheDocument();
  });
});
