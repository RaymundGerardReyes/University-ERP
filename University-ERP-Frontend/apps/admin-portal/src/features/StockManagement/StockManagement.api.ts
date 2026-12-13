import { CreateStockItemPayload, inventoryApi } from '@university-erp/api-clients';
import { AdjustStockPayload } from '@university-erp/domain-viewmodels';

export const fetchStockItems = async () => {
    return inventoryApi.getStockItems();
};

export const createStockItem = async (payload: CreateStockItemPayload) => {
    return inventoryApi.createStockItem(payload);
};

export const adjustStockLevels = async (payload: AdjustStockPayload) => {
    return inventoryApi.adjustStock(payload);
};
