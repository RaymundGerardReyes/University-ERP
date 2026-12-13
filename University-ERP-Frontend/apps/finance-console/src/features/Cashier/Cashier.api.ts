import { apiClient } from '@university-erp/api-clients';
import { CashierTransactionDto, ProcessCashPaymentPayload, ProcessCashPaymentResponse } from './Cashier.types';
import { toSafeArray } from '../../utils/arrayUtils';

export const paymentGatewayApi = {
  getQueue: async (): Promise<CashierTransactionDto[]> => {
    const response = await apiClient.get<CashierTransactionDto[]>('/finance/cashier/queue');
    return toSafeArray<CashierTransactionDto>(response.data);
  },

  processPayment: async (payload: ProcessCashPaymentPayload): Promise<ProcessCashPaymentResponse> => {
    const response = await apiClient.post<ProcessCashPaymentResponse>('/finance/cashier/process', payload);
    return response.data;
  }
};

export const cashierTerminalApi = paymentGatewayApi;
