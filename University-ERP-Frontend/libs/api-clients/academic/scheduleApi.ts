import { apiClient } from '../apiClient';

const BASE_URL = '/academic/schedule';

export interface ScheduleEvent {
    id: string;
    title: string;
    type: 'Class' | 'Consultation' | 'Meeting';
    dayOfWeek: string;
    time: string;
    location: string;
}

export const scheduleApi = {
    getWeeklySchedule: async (facultyId: string): Promise<ScheduleEvent[]> => {
        try {
            const response = await apiClient.get<ScheduleEvent[]>(`${BASE_URL}/${facultyId}/weekly`);
            return response.data;
        } catch (error) {
            throw error;
        }
    }
};