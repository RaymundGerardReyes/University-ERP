import { apiClient } from '../apiClient';
import { CheckoutItemPayload, CheckoutItemResponse } from '@university-erp/domain-viewmodels';

export interface CatalogItemDto {
  id: string;
  title: string;
  author: string;
  isbn: string;
  itemType: string;
  isAvailable: boolean;
  currentBorrowerId?: string | null;
}

export interface AddCatalogItemPayload {
  title: string;
  author: string;
  isbn: string;
  itemType: string;
}

const BASE_URL = '/library/catalog';

export const libraryCatalogApi = {
  getCatalog: async (): Promise<CatalogItemDto[]> => {
    const response = await apiClient.get<CatalogItemDto[]>(BASE_URL);
    return response.data;
  },

  addItem: async (payload: AddCatalogItemPayload): Promise<{ itemId: string; status: string }> => {
    const response = await apiClient.post<{ itemId: string; status: string }>(BASE_URL, payload);
    return response.data;
  },

  checkoutItem: async (itemId: string, payload: CheckoutItemPayload): Promise<CheckoutItemResponse> => {
    const response = await apiClient.post<CheckoutItemResponse>(`${BASE_URL}/${itemId}/checkout`, payload);
    return response.data;
  },

  returnItem: async (itemId: string): Promise<{ itemId: string; status: string }> => {
    const response = await apiClient.post<{ itemId: string; status: string }>(`${BASE_URL}/${itemId}/return`);
    return response.data;
  }
};
