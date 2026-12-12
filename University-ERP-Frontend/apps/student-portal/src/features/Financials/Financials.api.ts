import { apiClient } from '@university-erp/api-clients';
import { StudentInvoiceDto } from './Financials.types';

export const financialsApi = {
    getCurrentTermInvoice: async (studentId: string, termId: string): Promise<StudentInvoiceDto> => {
        try {
            const response = await apiClient.get(`/finance/statements/${studentId}`);
            const data = response.data ?? {};
            const student = data.student ?? data.Student ?? {};
            const ledger = data.ledger ?? data.Ledger ?? [];
            const schedules = data.paymentSchedules ?? data.PaymentSchedules ?? [];

            const totalAssessed = Number(student.totalAssessed ?? student.TotalAssessed ?? 0);
            const totalPaid = Number(student.totalPaid ?? student.TotalPaid ?? 0);
            const currentBalance = Number(student.currentBalance ?? student.CurrentBalance ?? Math.max(0, totalAssessed - totalPaid));

            return {
                invoiceId: student.studentNumber ?? student.StudentNumber ?? `INV-${studentId.substring(0, 8)}`,
                termId: termId || 'AY-2026-2027',
                amountDue: totalAssessed > 0 ? totalAssessed : currentBalance,
                amountPaid: totalPaid,
                dueDate: student.lastPaymentDate ?? student.LastPaymentDate ?? new Date().toISOString().split('T')[0],
                status: currentBalance <= 0 && totalPaid > 0
                    ? 'PAID'
                    : totalPaid > 0
                        ? 'PARTIAL'
                        : 'UNPAID',
                breakdown: ledger.map((l: any) => ({
                    category: l.description ?? l.Description ?? l.type ?? l.Type ?? 'Tuition',
                    amount: Number(l.debit ?? l.Debit ?? l.credit ?? l.Credit ?? 0)
                })),
                installments: schedules.map((s: any) => ({
                    date: s.dueDate ?? s.DueDate ?? new Date().toISOString().split('T')[0],
                    amount: Number(s.amount ?? s.Amount ?? 0),
                    status: (s.status ?? s.Status) === 'PAID' || (s.status ?? s.Status) === 'Cleared' ? 'PAID' : 'PENDING'
                }))
            };
        } catch (err: any) {
            if (err?.response?.status === 404) {
                return {
                    invoiceId: `INV-${studentId.substring(0, 8)}`,
                    termId: termId || 'AY-2026-2027',
                    amountDue: 0,
                    amountPaid: 0,
                    dueDate: new Date().toISOString().split('T')[0],
                    status: 'UNPAID',
                    breakdown: [],
                    installments: []
                };
            }
            throw err;
        }
    }
};
