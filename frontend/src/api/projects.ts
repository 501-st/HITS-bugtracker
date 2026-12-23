import { queryOptions } from '@tanstack/react-query';
import { api } from './client';

export interface ProjectResponseDto {
  id: string;
  name: string;
  createdAt: string;
}

export const projectsQuery = queryOptions({
  queryKey: ['projects'],
  queryFn: async ({ signal }) => {
    const { data } = await api.get<ProjectResponseDto[]>('/projects', {
      signal,
    });
    return data;
  },
});

export const saveProject = async (name: string, id?: string) =>
  id
    ? (
        await api.patch<ProjectResponseDto>(`/projects/${id}`, {
          newName: name,
        })
      ).data
    : (await api.post<ProjectResponseDto>('/projects', { name })).data;

export const deleteProject = async (id: string) => {
  await api.delete(`/projects/${id}`);
};
