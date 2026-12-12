import { apiClient } from '../apiClient';

const BASE_URL = '/academic/documents';

export interface FacultyDocument {
    id: string;
    name: string;
    category: 'Syllabus' | 'Policy' | 'Form' | 'Research';
    uploadDate: string;
    size: string;
}

export const documentsApi = {
    getDocuments: async (facultyId: string): Promise<FacultyDocument[]> => {
        try {
            const response = await apiClient.get<FacultyDocument[]>(`${BASE_URL}/${facultyId}`);
            return response.data;
        } catch (error) {
            throw error;
        }
    }
};