import { procurementApi } from '@university-erp/api-clients';
import { CreatePurchaseOrderPayload } from '@university-erp/domain-viewmodels';

export const submitPurchaseOrder = async (payload: CreatePurchaseOrderPayload) => {
    return procurementApi.createPurchaseOrder(payload);
};

export const fetchRecentOrders = async () => {
    return procurementApi.getPurchaseOrders();
};
