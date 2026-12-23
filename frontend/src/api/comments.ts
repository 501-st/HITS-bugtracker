import { queryOptions } from '@tanstack/react-query';
import { api } from './client';

export interface CommentResponseDto {
  id: string;
  ticketId: string;
  authorId: string | null;
  authorFullName: string;
  text: string;
  createdAt: string;
  updatedAt: string | null;
}

const commentsUrl = (projectId: string, ticketId: string) =>
  `/projects/${projectId}/tickets/${ticketId}/comments`;

export const commentsQuery = (projectId: string, ticketId: string) =>
  queryOptions({
    queryKey: ['projects', projectId, 'ticket', ticketId, 'comments'],
    queryFn: async ({ signal }) =>
      (
        await api.get<CommentResponseDto[]>(commentsUrl(projectId, ticketId), {
          signal,
        })
      ).data,
  });

export const saveComment = async (
  projectId: string,
  ticketId: string,
  text: string,
  id?: string,
) =>
  id
    ? (
        await api.patch<CommentResponseDto>(
          `${commentsUrl(projectId, ticketId)}/${id}`,
          { text },
        )
      ).data
    : (
        await api.post<CommentResponseDto>(commentsUrl(projectId, ticketId), {
          text,
        })
      ).data;

export const deleteComment = async (
  projectId: string,
  ticketId: string,
  id: string,
) => {
  await api.delete(`${commentsUrl(projectId, ticketId)}/${id}`);
};
