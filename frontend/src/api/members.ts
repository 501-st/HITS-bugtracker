import { queryOptions } from '@tanstack/react-query';
import { api } from './client';

export enum ProjectRole {
  Tester = 'Tester',
  Developer = 'Developer',
  TeamLead = 'TeamLead',
}

export interface MembershipResponseDto {
  projectId: string;
  userId: string;
  userName: string;
  email: string | null;
  fullName: string;
  role: ProjectRole;
  createdAt: string;
}

export const membersQuery = (projectId: string) =>
  queryOptions({
    queryKey: ['projects', projectId, 'members'],
    queryFn: async ({ signal }) =>
      (
        await api.get<MembershipResponseDto[]>(
          `/projects/${projectId}/members`,
          { signal },
        )
      ).data,
  });

export const saveMember = async (
  projectId: string,
  userId: string,
  role: ProjectRole,
  edit: boolean,
) =>
  edit
    ? (
        await api.patch<MembershipResponseDto>(
          `/projects/${projectId}/members/${userId}`,
          { role },
        )
      ).data
    : (
        await api.post<MembershipResponseDto>(
          `/projects/${projectId}/members`,
          { userId, role },
        )
      ).data;

export const removeMember = async (projectId: string, userId: string) => {
  await api.delete(`/projects/${projectId}/members/${userId}`);
};
