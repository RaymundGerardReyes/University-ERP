import { apiClient } from '@university-erp/api-clients';

// The IdentityAccess bounded context handles role administration
const BASE_URL = '/platform/identity/admin/roles';

export interface SecurityRole {
    id: string;
    name: string;
    description: string;
    userCount: number;
    isSystem: boolean;
    riskLevel?: string;
    users?: number;
    access?: string;
}

// Removed mock platform role API 
export const fetchSystemRoles = async () => {
  return roleApi.getRoles();
};

export const roleApi = {
    getRoles: async (): Promise<SecurityRole[]> => {
        try {
            const response = await apiClient.get<SecurityRole[]>(BASE_URL);
            return response.data;
        } catch (error) {
            // Throw error to TanStack React Query boundary
            throw error;
        }
    }
};