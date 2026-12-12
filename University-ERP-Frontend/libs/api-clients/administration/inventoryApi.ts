import { apiClient } from '../apiClient';
import { AdjustStockPayload, AdjustStockResponse } from '@university-erp/domain-viewmodels';

const BASE_URL = '/inventory';

export const inventoryApi = {
  adjustStock: async (payload: AdjustStockPayload): Promise<AdjustStockResponse> => {
    try {
      const response = await apiClient.post<AdjustStockResponse>(`${BASE_URL}/stock/${payload.stockItemId}/adjust`, {
        amount: payload.amount,
        reason: payload.reason
      });
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
