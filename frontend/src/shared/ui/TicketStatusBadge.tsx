import clsx from 'clsx';
import type { TicketStatus } from '../../api/tickets';
import { statusLabels } from '../helpers/ticketLabels';
import styles from './TicketStatusBadge.module.css';

export const TicketStatusBadge = ({
  status,
  label = statusLabels[status],
  compact = false,
}: {
  status: TicketStatus;
  label?: string;
  compact?: boolean;
}) => (
  <span
    className={clsx(styles.badge, styles[status], compact && styles.compact)}
  >
    {label}
  </span>
);
