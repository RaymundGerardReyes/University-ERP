import { apiClient } from '../apiClient';
import { CreatePurchaseOrderPayload, CreatePurchaseOrderResponse } from '@university-erp/domain-viewmodels';

const BASE_URL = '/procurement';

export const procurementApi = {
  createPurchaseOrder: async (payload: CreatePurchaseOrderPayload): Promise<CreatePurchaseOrderResponse> => {
    try {
      const response = await apiClient.post<CreatePurchaseOrderResponse>(`${BASE_URL}/orders`, payload);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
