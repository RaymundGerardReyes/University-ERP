import { apiClient } from '../apiClient';
import { HealthAppointmentViewModel } from '@university-erp/domain-viewmodels';

const BASE_URL = '/health';

export const healthCenterApi = {
  getAppointments: async (studentId: string): Promise<HealthAppointmentViewModel[]> => {
    try {
      const response = await apiClient.get<HealthAppointmentViewModel[]>(`${BASE_URL}/appointments/${studentId}`);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
