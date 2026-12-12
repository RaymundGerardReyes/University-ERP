import { apiClient } from '../apiClient';
import { CounselingSessionViewModel } from '@university-erp/domain-viewmodels';

const BASE_URL = '/guidance';

export const guidanceApi = {
  getSessions: async (studentId: string): Promise<CounselingSessionViewModel[]> => {
    try {
      const response = await apiClient.get<CounselingSessionViewModel[]>(`${BASE_URL}/sessions/${studentId}`);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
