import { apiClient } from '@university-erp/api-clients';
import { AdmissionCaseDto, AssignCaseRequest } from './AdmissionCases.types';

export const admissionCasesApi = {
    getActiveCases: async (): Promise<AdmissionCaseDto[]> => {
        const response = await apiClient.get('/admissions/cases/active');
        return response.data;
    },
    
    assignCase: async (request: AssignCaseRequest): Promise<AdmissionCaseDto> => {
        const response = await apiClient.post(`/admissions/cases/${request.caseId}/assign`, request);
        return response.data;
    }
};
