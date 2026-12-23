import { queryOptions } from '@tanstack/react-query';
import { api, getStatus } from './client';

interface LoginDto {
  userName: string;
  password: string;
}

export enum SystemRole {
  Admin = 'Admin',
}

export interface CurrentUserResponseDto {
  id: string;
  userName: string;
  email: string | null;
  fullName: string;
  roles: SystemRole[];
  createdAt: string;
}

export const sessionKey = ['session'] as const;

export const sessionQuery = queryOptions({
  queryKey: sessionKey,
  queryFn: async ({ signal }) => {
    try {
      const { data } = await api.get<CurrentUserResponseDto>('/users/me', {
        signal,
      });
      return data;
    } catch (error) {
      if (getStatus(error) === 401) return null;
      throw error;
    }
  },
});

export const login = async (input: LoginDto) => {
  const { data } = await api.post<CurrentUserResponseDto>('/auth/login', input);
  return data;
};

export const logout = async () => {
  await api.post('/auth/logout');
};
