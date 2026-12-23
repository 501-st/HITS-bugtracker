import { queryOptions } from '@tanstack/react-query';
import { api } from './client';
import type { TicketPriority, TicketResponseDto } from './tickets';

interface FixPlanItem {
  ticket: TicketResponseDto;
  reason: string | null;
}

export interface FixPlanResponse {
  projectId: string;
  groups: { priority: TicketPriority | null; items: FixPlanItem[] }[];
}

export interface FixPlanSelection {
  ticketId: string;
  reason: string | null;
}

const fixPlanUrl = (projectId: string) => `/projects/${projectId}/fix-plan`;
export const fixPlanKey = (projectId: string) =>
  ['projects', projectId, 'fix-plan'] as const;

export const fixPlanQuery = (projectId: string) =>
  queryOptions({
    queryKey: fixPlanKey(projectId),
    queryFn: async ({ signal }) =>
      (await api.get<FixPlanResponse>(fixPlanUrl(projectId), { signal })).data,
  });

export const saveFixPlan = async (
  projectId: string,
  items: FixPlanSelection[],
) => (await api.put<FixPlanResponse>(fixPlanUrl(projectId), { items })).data;
