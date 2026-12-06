import type { ApiResultResponse } from '@/shared/types/api';
import type { LoginRequest, RegisterRequest, UserDto, UserLoginDto } from '@/features/auth/types';
import apiClient from '@/shared/api/client';

const userEndpoint = '/users';

export const login = async (loginRequest: LoginRequest): Promise<UserLoginDto> => {
  const response = await apiClient.post<ApiResultResponse<UserLoginDto>>(
    `${userEndpoint}/login`,
    loginRequest,
  );

  if (!response.data.value) {
    throw new Error('Login failed: the server returned an empty response.');
  }

  return response.data.value;
};

export const register = async (request: RegisterRequest): Promise<UserDto> => {
  const response = await apiClient.post<ApiResultResponse<UserDto>>(
    `${userEndpoint}/register`,
    request,
  );

  if (!response.data.value) {
    throw new Error('Registration failed: the server returned an empty response.');
  }

  return response.data.value;
};

export const getCurrentUser = async (): Promise<UserDto> => {
  const response = await apiClient.get<ApiResultResponse<UserDto>>(`${userEndpoint}/me`);

  if (!response.data.value) {
    throw new Error('Failed to load the current user.');
  }

  return response.data.value;
};
