import { apiClient } from '@university-erp/api-clients';
import { InvoiceDto, IssueInvoicePayload, IssueInvoiceResponse } from './Invoicing.types';
import { toSafeArray } from '../../utils/arrayUtils';

export const invoicingApi = {
  getAllInvoices: async (termId?: string): Promise<InvoiceDto[]> => {
    const response = await apiClient.get<InvoiceDto[]>('/finance/invoices', {
      params: termId ? { termId } : undefined
    });
    return toSafeArray<InvoiceDto>(response.data);
  },

  issueInvoice: async (payload: IssueInvoicePayload): Promise<IssueInvoiceResponse> => {
    const response = await apiClient.post<IssueInvoiceResponse>('/finance/invoices', payload);
    return response.data;
  }
};
