import { apiClient } from '../apiClient';
import { OnboardEmployeePayload, OnboardEmployeeResponse } from '@university-erp/domain-viewmodels';

const BASE_URL = '/hr';

export const hrApi = {
  onboardEmployee: async (payload: OnboardEmployeePayload): Promise<OnboardEmployeeResponse> => {
    try {
      const response = await apiClient.post<OnboardEmployeeResponse>(`${BASE_URL}/employees/onboard`, payload);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
