import { apiClient } from '../apiClient';
import { RegisterAssetPayload, RegisterAssetResponse } from '@university-erp/domain-viewmodels';

export interface AssetDto {
  id: string;
  name: string;
  category: string;
  serialNumber: string;
  value: number;
  status: string;
  acquiredOnUtc: string;
}

const BASE_URL = '/assets';

export const assetManagementApi = {
  getAssets: async (): Promise<AssetDto[]> => {
    const response = await apiClient.get<AssetDto[]>(BASE_URL);
    return response.data;
  },

  registerAsset: async (payload: RegisterAssetPayload): Promise<RegisterAssetResponse> => {
    const response = await apiClient.post<RegisterAssetResponse>(`${BASE_URL}/register`, payload);
    return response.data;
  }
};
