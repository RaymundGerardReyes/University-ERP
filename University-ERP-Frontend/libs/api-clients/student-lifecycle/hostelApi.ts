import { apiClient } from '../apiClient';
import { RoomAllocationViewModel } from '@university-erp/domain-viewmodels';

const BASE_URL = '/hostel';

export const hostelApi = {
  getAllocation: async (studentId: string): Promise<RoomAllocationViewModel> => {
    try {
      const response = await apiClient.get<RoomAllocationViewModel>(`${BASE_URL}/allocation/${studentId}`);
      return response.data;
    } catch (error) {
      throw error;
    }
  }
};
