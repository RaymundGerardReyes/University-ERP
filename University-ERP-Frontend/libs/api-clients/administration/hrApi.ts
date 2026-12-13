import { apiClient } from '../apiClient';
import { OnboardEmployeePayload, OnboardEmployeeResponse } from '@university-erp/domain-viewmodels';

export interface EmployeeDto {
  id: string;
  firstName: string;
  lastName: string;
  role: string;
  departmentId: string;
  status: string;
  hiredOnUtc: string;
}

const BASE_URL = '/hr';

export const hrApi = {
  getEmployees: async (): Promise<EmployeeDto[]> => {
    const response = await apiClient.get<EmployeeDto[]>(`${BASE_URL}/employees`);
    return response.data;
  },

  onboardEmployee: async (payload: OnboardEmployeePayload): Promise<OnboardEmployeeResponse> => {
    const response = await apiClient.post<OnboardEmployeeResponse>(`${BASE_URL}/employees/onboard`, payload);
    return response.data;
  }
};
