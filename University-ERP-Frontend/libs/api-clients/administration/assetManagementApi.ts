import { apiClient } from '../apiClient';
import { RegisterAssetPayload, RegisterAssetResponse } from '@university-erp/domain-viewmodels';

const BASE_URL = '/assets';

export const assetManagementApi = {
  registerAsset: async (payload: RegisterAssetPayload): Promise<RegisterAssetResponse> => {
    try {
      const response = await apiClient.post<RegisterAssetResponse>(`${BASE_URL}/register`, payload);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
