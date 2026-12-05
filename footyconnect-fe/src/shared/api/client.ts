import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { getStoredAccessToken } from '@/features/auth/lib/auth';
import type { ApiResultResponse } from '@/shared/types/api';
import { ApiError } from './errors';

const apiClient = axios.create({
  baseURL:
    import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5183/api',
  headers: {
    'Content-Type': 'application/json',
  },
});

apiClient.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  const accessToken = getStoredAccessToken();
  if (accessToken) {
    config.headers.Authorization = `Bearer ${accessToken}`;
  }

  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ApiResultResponse<unknown>>) => {
    const status = error.response?.status;
    const serverMessage = error.response?.data?.error?.message;

    const message =
      serverMessage ??
      (status === 401
        ? 'Invalid email or password.'
        : status === 404
          ? 'User not found.'
          : error.response
            ? 'Request failed. Please try again.'
            : 'Network error. Please check your connection and try again.');

    return Promise.reject(new ApiError(message, status));
  },
);

export default apiClient;