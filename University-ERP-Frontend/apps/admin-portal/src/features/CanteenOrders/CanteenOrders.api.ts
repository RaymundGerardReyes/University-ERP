import { canteenApi } from '@university-erp/api-clients';

export const fetchCanteenMetrics = async () => {
    return canteenApi.getMetrics();
};
