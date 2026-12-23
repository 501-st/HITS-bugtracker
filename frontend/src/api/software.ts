import { queryOptions } from '@tanstack/react-query';
import { api } from './client';

export interface SoftwareResponseDto {
  id: string;
  projectId: string;
  name: string;
  createdAt: string;
}

export const softwareQuery = (projectId: string) =>
  queryOptions({
    queryKey: ['projects', projectId, 'software'],
    queryFn: async ({ signal }) =>
      (
        await api.get<SoftwareResponseDto[]>(
          `/projects/${projectId}/software`,
          { signal },
        )
      ).data,
  });

export const saveSoftware = async (
  projectId: string,
  name: string,
  id?: string,
) =>
  id
    ? (
        await api.patch<SoftwareResponseDto>(
          `/projects/${projectId}/software/${id}`,
          { newName: name },
        )
      ).data
    : (
        await api.post<SoftwareResponseDto>(`/projects/${projectId}/software`, {
          name,
        })
      ).data;

export const deleteSoftware = async (projectId: string, id: string) => {
  await api.delete(`/projects/${projectId}/software/${id}`);
};
