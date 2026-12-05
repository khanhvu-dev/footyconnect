import { useMutation } from '@tanstack/react-query';
import { login } from '@/features/auth/services/user';
import type { LoginRequest, UserLoginDto } from '@/features/auth/types';

export const useLogin = () => {
  return useMutation<UserLoginDto, Error, LoginRequest>({
    mutationFn: (loginRequest: LoginRequest) => login(loginRequest),
  });
};