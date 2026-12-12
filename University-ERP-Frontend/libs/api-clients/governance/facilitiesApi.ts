import { apiClient } from '../apiClient';
import { FacilityBookingPayload, FacilityBookingResponse } from '@university-erp/domain-viewmodels';

const BASE_URL = '/facilities';

export const facilitiesApi = {
  bookFacility: async (payload: FacilityBookingPayload): Promise<FacilityBookingResponse> => {
    try {
      const response = await apiClient.post<FacilityBookingResponse>(`${BASE_URL}/reservations/book`, payload);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
