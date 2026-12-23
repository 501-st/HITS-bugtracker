import { queryOptions } from '@tanstack/react-query';
import { api } from './client';

export interface UserResponseDto {
  id: string;
  userName: string;
  email: string | null;
  fullName: string;
  createdAt: string;
}

interface ChangeUserDto {
  fullName: string;
  email: string;
}

interface CreateUserDto extends ChangeUserDto {
  userName: string;
  password: string;
}

export const usersQuery = queryOptions({
  queryKey: ['users'],
  queryFn: async ({ signal }) =>
    (await api.get<UserResponseDto[]>('/users', { signal })).data,
});

export const createUser = async (input: CreateUserDto) =>
  (await api.post<UserResponseDto>('/users', input)).data;

export const editUser = async (id: string, input: ChangeUserDto) =>
  (await api.patch<UserResponseDto>(`/users/${id}`, input)).data;

export const deleteUser = async (id: string) => {
  await api.delete(`/users/${id}`);
};
