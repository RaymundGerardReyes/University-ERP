import { apiClient } from '../apiClient';
import { AdjustStockPayload, AdjustStockResponse } from '@university-erp/domain-viewmodels';

export interface StockItemDto {
  id: string;
  itemName: string;
  category: string;
  quantity: number;
  reorderLevel: number;
  storageLocation: string;
  isLowStock: boolean;
  lastUpdatedUtc: string;
}

export interface CreateStockItemPayload {
  itemName: string;
  category: string;
  initialQuantity: number;
  reorderLevel: number;
  storageLocation: string;
}

const BASE_URL = '/inventory';

export const inventoryApi = {
  getStockItems: async (): Promise<StockItemDto[]> => {
    const response = await apiClient.get<StockItemDto[]>(`${BASE_URL}/stock`);
    return response.data;
  },

  createStockItem: async (payload: CreateStockItemPayload): Promise<{ stockItemId: string; status: string }> => {
    const response = await apiClient.post<{ stockItemId: string; status: string }>(`${BASE_URL}/stock`, payload);
    return response.data;
  },

  adjustStock: async (payload: AdjustStockPayload): Promise<AdjustStockResponse> => {
    const response = await apiClient.post<AdjustStockResponse>(`${BASE_URL}/stock/${payload.stockItemId}/adjust`, {
      amount: payload.amount,
      reason: payload.reason
    });
    return response.data;
  }
};
