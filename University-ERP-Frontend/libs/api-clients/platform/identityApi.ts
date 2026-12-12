import { createLogger } from '@university-erp/core-logger';
import { AuthResponseViewModel } from '@university-erp/domain-viewmodels';
import { apiClient } from '../apiClient';

// 1. Initialize the Structured Logger
const logger = createLogger('api-clients', 'IdentityApi');
const BASE_URL = '/platform/identity';

export const identityApi = {
  register: async (data: { email: string; firstName: string; lastName: string; password: string; role?: string }): Promise<void> => {
    logger.info('Dispatching RegisterUserCommand to backend', { email: data.email });
    try {
      // 2. Exact match to the C# Backend Command
      await apiClient.post(`${BASE_URL}/register`, data);
      logger.debug('Backend registration successful');
    } catch (error) {
      logger.error('Registration API failed', error);
      throw error;
    }
  },

  login: async (credentials: any): Promise<AuthResponseViewModel> => {
    logger.info('Dispatching Login query');
    const response = await apiClient.post<AuthResponseViewModel>(`${BASE_URL}/login`, credentials);
    return response.data;
  },

  verifyMfa: async (code: string): Promise<void> => {
    logger.info('Dispatching MFA verification', { code });
    await apiClient.post(`${BASE_URL}/mfa/verify`, { code });
  },

  requestPasswordReset: async (email: string): Promise<void> => {
    logger.info('Dispatching Password Reset Request', { email });
    await apiClient.post(`${BASE_URL}/password/reset`, { email });
  },

  getSessions: async (): Promise<any> => {
    logger.info('Fetching active sessions');
    const response = await apiClient.get(`${BASE_URL}/sessions`);
    return response.data;
  }
};