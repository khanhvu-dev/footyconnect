export type UserDto = {
  id: string;
  email: string;
  userRole: UserRole;
  name?: string | null;
  preferredPosition?: string | null;
  skillLevel?: SkillLevel | null;
};

export type LoginRequest = {
  email: string;
  password: string;
};

export type RegisterRequest = {
  email: string;
  password: string;
};

export type UserLoginDto = {
  user: UserDto;
  accessToken: string;
};

export enum UserRole {
  NormalUser,
  Admin,
}

export enum SkillLevel {
  Beginner,
  Intermediate,
  Advanced,
}
