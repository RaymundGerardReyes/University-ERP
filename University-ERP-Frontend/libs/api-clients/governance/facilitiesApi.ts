import { apiClient } from '../apiClient';
import { FacilityBookingPayload, FacilityBookingResponse } from '@university-erp/domain-viewmodels';

export interface FacilityReservationDto {
  id: string;
  roomName: string;
  reservedBy: string;
  startTime: string;
  endTime: string;
  status: string;
}

const BASE_URL = '/facilities';

export const facilitiesApi = {
  getReservations: async (): Promise<FacilityReservationDto[]> => {
    const response = await apiClient.get<FacilityReservationDto[]>(`${BASE_URL}/reservations`);
    return response.data;
  },

  bookFacility: async (payload: FacilityBookingPayload): Promise<FacilityBookingResponse> => {
    const response = await apiClient.post<FacilityBookingResponse>(`${BASE_URL}/reservations/book`, payload);
    return response.data;
  }
};
