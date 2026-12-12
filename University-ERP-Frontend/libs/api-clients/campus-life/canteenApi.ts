import { apiClient } from '../apiClient';
import { ReserveMealPayload, ReserveMealResponse } from '@university-erp/domain-viewmodels';

const BASE_URL = '/canteen';

export const canteenApi = {
  reserveMeal: async (payload: ReserveMealPayload): Promise<ReserveMealResponse> => {
    try {
      const response = await apiClient.post<ReserveMealResponse>(`${BASE_URL}/reservations`, payload);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
