import { queryOptions } from '@tanstack/react-query';
import { api } from './client';

export enum TicketStatus {
  New = 'New',
  InProgress = 'InProgress',
  Fixed = 'Fixed',
  OnReview = 'OnReview',
  NeedsRework = 'NeedsRework',
  Closed = 'Closed',
}

export enum TicketPriority {
  Low = 'Low',
  Medium = 'Medium',
  High = 'High',
}

export interface TicketResponseDto {
  id: string;
  projectId: string;
  softwareId: string;
  authorId: string | null;
  authorFullName: string;
  description: string;
  steps: string;
  status: TicketStatus;
  assigneeId: string | null;
  assigneeFullName: string | null;
  priority: TicketPriority | null;
  deadline: string | null;
  mergeRequestUrl: string | null;
  releaseVersion: string | null;
  attachmentName: string | null;
  createdAt: string;
}

export interface CreateTicketDto {
  softwareId: string;
  description: string;
  steps: string;
}

export interface TicketFilters {
  softwareId?: string;
  status?: TicketStatus;
  priority?: TicketPriority;
  assigneeId?: string;
  deadlineFrom?: string;
  deadlineTo?: string;
}

export interface ManageTicketDto {
  assigneeId: string | null;
  priority: TicketPriority | null;
  deadline: string | null;
}

export interface ChangeTicketStatusDto {
  status: TicketStatus;
  mergeRequestUrl?: string;
  releaseVersion?: string;
}

const ticketUrl = (projectId: string, ticketId: string) =>
  `/projects/${projectId}/tickets/${ticketId}`;

export const ticketAttachmentUrl = (projectId: string, ticketId: string) =>
  api.getUri({ url: `${ticketUrl(projectId, ticketId)}/attachment` });

export const ticketsKey = (projectId: string) =>
  ['projects', projectId, 'tickets'] as const;

export const ticketsQuery = (projectId: string, filters?: TicketFilters) =>
  queryOptions({
    queryKey:
      filters && Object.values(filters).some(Boolean)
        ? [...ticketsKey(projectId), filters]
        : ticketsKey(projectId),
    queryFn: async ({ signal }) =>
      (
        await api.get<TicketResponseDto[]>(`/projects/${projectId}/tickets`, {
          signal,
          params: filters,
        })
      ).data,
  });

export const ticketQuery = (projectId: string, ticketId: string) =>
  queryOptions({
    queryKey: ['projects', projectId, 'ticket', ticketId],
    queryFn: async ({ signal }) =>
      (
        await api.get<TicketResponseDto>(ticketUrl(projectId, ticketId), {
          signal,
        })
      ).data,
  });

const ticketForm = (input: CreateTicketDto) => {
  const form = new FormData();
  form.set('softwareId', input.softwareId);
  form.set('description', input.description);
  form.set('steps', input.steps);
  return form;
};

export const createTicket = async (
  projectId: string,
  input: CreateTicketDto,
  attachment?: File,
) => {
  const form = ticketForm(input);
  if (attachment) form.set('attachment', attachment);
  return (
    await api.post<TicketResponseDto>(`/projects/${projectId}/tickets`, form)
  ).data;
};

export const editTicket = async (
  projectId: string,
  ticketId: string,
  input: CreateTicketDto,
  attachment?: File | null,
) => {
  const url = ticketUrl(projectId, ticketId);
  if (attachment === undefined) {
    return (await api.patch<TicketResponseDto>(`${url}/details`, input)).data;
  }

  const form = ticketForm(input);
  if (attachment) form.set('attachment', attachment);
  else form.set('removeAttachment', 'true');

  return (
    await api.patch<TicketResponseDto>(`${url}/details-with-attachment`, form)
  ).data;
};

export const manageTicket = async (
  projectId: string,
  ticketId: string,
  input: ManageTicketDto,
) =>
  (await api.patch<TicketResponseDto>(ticketUrl(projectId, ticketId), input))
    .data;
    
export const changeTicketStatus = async (
  projectId: string,
  ticketId: string,
  input: ChangeTicketStatusDto,
) =>
  (
    await api.patch<TicketResponseDto>(
      `${ticketUrl(projectId, ticketId)}/status`,
      input,
    )
  ).data;
