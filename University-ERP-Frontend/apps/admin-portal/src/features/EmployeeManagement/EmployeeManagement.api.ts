import { hrApi } from '@university-erp/api-clients';
import { OnboardEmployeePayload } from '@university-erp/domain-viewmodels';

export const onboardNewEmployee = async (payload: OnboardEmployeePayload) => {
    return hrApi.onboardEmployee(payload);
};

export const fetchActiveEmployees = async () => {
    return hrApi.getEmployees();
};
