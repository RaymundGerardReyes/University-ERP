import { apiClient } from '../apiClient';

const BASE_URL = '/academic/assessments';

export interface StudentGradeRecord {
    studentId: string;
    studentName: string;
    prelim: number | null;
    midterm: number | null;
    final: number | null;
    status: 'Graded' | 'Pending' | 'Incomplete';
}

export const assessmentApi = {
    getGradebook: async (sectionId: string): Promise<StudentGradeRecord[]> => {
        try {
            const response = await apiClient.get<StudentGradeRecord[]>(`${BASE_URL}/gradebook/${sectionId}`);
            return response.data;
        } catch (error) {
            throw error;
        }
    },
    submitGrades: async (sectionId: string, payload: any): Promise<boolean> => {
        try {
            await apiClient.post(`${BASE_URL}/gradebook/${sectionId}/submit`, payload);
            return true;
        } catch (error) {
            throw error;
        }
    },
    getExamSessions: async (): Promise<any[]> => {
        try {
            const response = await apiClient.get('/academic/examination/sessions');
            return response.data;
        } catch (error) {
            console.error('Failed to get exam sessions', error);
            throw error;
        }
    }
};