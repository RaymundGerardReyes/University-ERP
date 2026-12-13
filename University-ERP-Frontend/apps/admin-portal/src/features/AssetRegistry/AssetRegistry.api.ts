import { assetManagementApi } from '@university-erp/api-clients';
import { RegisterAssetPayload } from '@university-erp/domain-viewmodels';

export const registerNewAsset = async (payload: RegisterAssetPayload) => {
    return assetManagementApi.registerAsset(payload);
};

export const fetchAssetInventory = async () => {
    return assetManagementApi.getAssets();
};
