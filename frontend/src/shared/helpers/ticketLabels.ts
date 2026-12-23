import { TicketPriority, TicketStatus } from '../../api/tickets';

export const statusLabels: Record<TicketStatus, string> = {
  [TicketStatus.New]: 'Новый',
  [TicketStatus.InProgress]: 'В работе',
  [TicketStatus.Fixed]: 'Исправлен',
  [TicketStatus.OnReview]: 'На проверке',
  [TicketStatus.NeedsRework]: 'На доработке',
  [TicketStatus.Closed]: 'Закрыт',
};

export const priorityLabels: Record<TicketPriority, string> = {
  [TicketPriority.Low]: 'Низкий',
  [TicketPriority.Medium]: 'Средний',
  [TicketPriority.High]: 'Высокий',
};

export const statusOptions = Object.entries(statusLabels).map(
  ([value, label]) => ({ value, label }),
);
export const priorityOptions = Object.entries(priorityLabels).map(
  ([value, label]) => ({ value, label }),
);
