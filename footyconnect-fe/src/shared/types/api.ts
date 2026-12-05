export type ApiErrorPayload = {
  code: string;
  message: string;
};

export type ApiResultResponse<T> = {
  value: T | null;
  isSuccess: boolean;
  isFailure: boolean;
  error: ApiErrorPayload | null;
};