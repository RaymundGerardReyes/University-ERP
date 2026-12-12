import { describe, it, expect, vi, beforeEach } from 'vitest';
import { apiClient } from '../../../libs/api-clients/apiClient';
import { lmsApi } from '../../../libs/api-clients/academic/lmsApi';
import { registrarApi } from '../../../libs/api-clients/academic/registrarApi';
import { advisingApi } from '../../../libs/api-clients/academic/advisingApi';
import { financialsApi } from '../../../apps/student-portal/src/features/Financials/Financials.api';

describe('Shared API Client Transport & Financials Contract Regression', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('routes lmsApi, registrarApi, and advisingApi through apiClient with NO double /api/v1 prefix', async () => {
    const getSpy = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: [] } as any);

    await lmsApi.getCourseContent('SEC-101');
    await registrarApi.getEnrollmentValidationQueue();
    await advisingApi.getAdvisees('FAC-001');

    const calledUrls = getSpy.mock.calls.map(([url]) => String(url));
    expect(calledUrls).toEqual([
      '/academic/lms/courses/SEC-101/content',
      '/academic/registrar/enrollment/validation-queue',
      '/academic/advising/FAC-001/advisees',
    ]);
    for (const url of calledUrls) {
      expect(url.startsWith('/api/')).toBe(false);
    }
  });

  it('parses camelCase StatementsEndpoint payload accurately and never masks 500 errors as $0 PAID', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValueOnce({
      data: {
        student: {
          studentNumber: '2026-STU01',
          totalAssessed: 10000,
          totalPaid: 4000,
          currentBalance: 6000,
          lastPaymentDate: '2026-12-01',
        },
        ledger: [{ description: 'Fall Tuition', debit: 10000, credit: 0 }],
        paymentSchedules: [{ dueDate: '2026-12-20', amount: 3000, status: 'DUE' }],
      },
    } as any);

    const invoice = await financialsApi.getCurrentTermInvoice('11111111-1111-1111-1111-111111111111', 'TERM-1');
    expect(invoice.invoiceId).toBe('2026-STU01');
    expect(invoice.amountDue).toBe(10000);
    expect(invoice.amountPaid).toBe(4000);
    expect(invoice.status).toBe('PARTIAL');

    vi.spyOn(apiClient, 'get').mockRejectedValueOnce({ response: { status: 500 }, message: 'Internal Server Error' });
    await expect(financialsApi.getCurrentTermInvoice('11111111-1111-1111-1111-111111111111', 'TERM-1')).rejects.toBeTruthy();
  });
});
