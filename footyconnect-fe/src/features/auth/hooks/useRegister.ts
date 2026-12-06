import { useMutation } from '@tanstack/react-query';
import { register } from '@/features/auth/services/user';
import type { RegisterRequest, UserDto } from '@/features/auth/types';

export const useRegister = () => {
  return useMutation<UserDto, Error, RegisterRequest>({
    mutationFn: (request: RegisterRequest) => register(request),
  });
};
