import { format, parseISO } from 'date-fns';

export const formatDate = (value: string | null) =>
  value ? format(parseISO(value), 'dd.MM.yyyy') : '—';
export const formatDateTime = (value: string) =>
  format(parseISO(value), 'dd.MM.yyyy HH:mm');
