import type { ApiResultResponse } from '@/shared/types/api';
import type { LoginRequest, UserLoginDto } from '@/features/auth/types';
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