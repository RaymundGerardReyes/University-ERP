import { apiClient } from '../apiClient';
import { CreatePurchaseOrderPayload, CreatePurchaseOrderResponse } from '@university-erp/domain-viewmodels';

export interface PurchaseOrderDto {
  id: string;
  vendorId: string;
  totalAmount: number;
  status: string;
  requestedOnUtc: string;
}

const BASE_URL = '/procurement';

export const procurementApi = {
  getPurchaseOrders: async (): Promise<PurchaseOrderDto[]> => {
    const response = await apiClient.get<PurchaseOrderDto[]>(`${BASE_URL}/orders`);
    return response.data;
  },

  createPurchaseOrder: async (payload: CreatePurchaseOrderPayload): Promise<CreatePurchaseOrderResponse> => {
    const response = await apiClient.post<CreatePurchaseOrderResponse>(`${BASE_URL}/orders`, payload);
    return response.data;
  }
};
