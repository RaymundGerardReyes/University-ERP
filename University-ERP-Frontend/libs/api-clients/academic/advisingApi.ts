import { apiClient } from '../apiClient';

const BASE_URL = '/academic/advising';

export interface Advisee {
    studentId: string;
    name: string;
    program: string;
    degreeProgress: number;
    status: 'On Track' | 'At Risk' | 'Action Required';
}

export const advisingApi = {
    getAdvisees: async (facultyId: string): Promise<Advisee[]> => {
        try {
            const response = await apiClient.get<Advisee[]>(`${BASE_URL}/${facultyId}/advisees`);
            return response.data;
        } catch (error) {
            throw error;
        }
    }
};