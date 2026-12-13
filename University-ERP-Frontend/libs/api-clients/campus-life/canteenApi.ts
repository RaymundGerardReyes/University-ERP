import { apiClient } from '../apiClient';
import { ReserveMealPayload, ReserveMealResponse } from '@university-erp/domain-viewmodels';

export interface MealReservationDto {
  id: string;
  studentId: string;
  mealPlanId: string;
  reservationDate: string;
  status: string;
  createdOnUtc: string;
}

export interface CanteenMetricsDto {
  activePlans: number;
  mealsServedToday: number;
  revenueToday: number;
  recentOrders: MealReservationDto[];
}

const BASE_URL = '/canteen';

export const canteenApi = {
  getMetrics: async (): Promise<CanteenMetricsDto> => {
    const response = await apiClient.get<CanteenMetricsDto>(`${BASE_URL}/metrics`);
    return response.data;
  },

  getReservations: async (): Promise<MealReservationDto[]> => {
    const response = await apiClient.get<MealReservationDto[]>(`${BASE_URL}/reservations`);
    return response.data;
  },

  reserveMeal: async (payload: ReserveMealPayload): Promise<ReserveMealResponse> => {
    const response = await apiClient.post<ReserveMealResponse>(`${BASE_URL}/reservations`, payload);
    return response.data;
  }
};
