import { apiClient } from '../apiClient';
import { AlumniViewModel } from '@university-erp/domain-viewmodels';

const BASE_URL = '/alumni';

export const alumniApi = {
  getAlumniStatus: async (studentId: string): Promise<AlumniViewModel> => {
    try {
      const response = await apiClient.get<AlumniViewModel>(`${BASE_URL}/status/${studentId}`);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
