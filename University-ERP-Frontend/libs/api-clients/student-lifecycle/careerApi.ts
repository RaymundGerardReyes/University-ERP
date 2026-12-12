import { apiClient } from '../apiClient';
import { JobPostingViewModel } from '@university-erp/domain-viewmodels';

const BASE_URL = '/career';

export const careerApi = {
  getJobPostings: async (): Promise<JobPostingViewModel[]> => {
    try {
      const response = await apiClient.get<JobPostingViewModel[]>(`${BASE_URL}/jobs`);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
