import axios from 'axios';

export const apiClient = axios.create({
    baseURL: '/api/v1',
    headers: {
        'Content-Type': 'application/json'
    }
});

apiClient.interceptors.request.use((config) => {
    const token = typeof localStorage !== 'undefined'
        ? localStorage.getItem('global_identity_token')
        : null;
    if (token) {
        config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
});
