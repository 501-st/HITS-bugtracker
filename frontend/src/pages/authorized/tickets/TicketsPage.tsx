import { Alert, TableCell, TableRow } from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { isMatch } from 'date-fns';
import { Plus } from 'lucide-react';
import { useState } from 'react';
import { Link, useLocation, useSearchParams } from 'react-router-dom';
import { membersQuery, ProjectRole } from '../../../api/members';
import { softwareQuery } from '../../../api/software';
import { TicketStatus, ticketsQuery } from '../../../api/tickets';
import type { TicketFilters, TicketPriority } from '../../../api/tickets';
import { useProjectWorkspace } from '../../../components/ProjectLayout/useProjectWorkspace';
import { formatDate } from '../../../shared/helpers/dates';
import {
  priorityLabels,
  priorityOptions,
  statusLabels,
  statusOptions,
} from '../../../shared/helpers/ticketLabels';
import { Button } from '../../../shared/ui/Button';
import { Input, SearchInput } from '../../../shared/ui/Input';
import { Select } from '../../../shared/ui/Select';
import { TicketStatusBadge } from '../../../shared/ui/TicketStatusBadge';
import { WorkspaceHeading, WorkspaceTable } from '../../../shared/ui/Workspace';
import { WorkspaceIcon } from '../../../shared/ui/WorkspaceIcon';
import { CreateTicketDialog } from './components/CreateTicketDialog/CreateTicketDialog';
import styles from './TicketsPage.module.css';

const all = (label: string) => ({ value: '', label });
const dateFilter = (value: string) =>
  /^\d{4}-\d{2}-\d{2}$/.test(value) && isMatch(value, 'yyyy-MM-dd')
    ? value
    : undefined;
const summary = [
  { status: TicketStatus.New, label: 'Новые' },
  { status: TicketStatus.InProgress, label: 'В работе' },
  { status: TicketStatus.OnReview, label: 'На проверке' },
  { status: TicketStatus.Closed, label: 'Закрытые' },
] as const;

export const TicketsPage = ({ mine = false }: { mine?: boolean }) => {
  const { project, user } = useProjectWorkspace();
  const [params, setParams] = useSearchParams();
  const location = useLocation();
  const [creating, setCreating] = useState(false);
  const software = useQuery(softwareQuery(project.id));
  const members = useQuery(membersQuery(project.id));
  const role = members.data?.find(({ userId }) => userId === user.id)?.role;
  const canCreate =
    role === ProjectRole.Tester || role === ProjectRole.TeamLead;
  const softwareOptions = (software.data ?? []).map(({ id, name }) => ({
    value: id,
    label: name,
  }));
  const softwareNames = new Map(
    softwareOptions.map(({ value: id, label }) => [id, label]),
  );
  const assignees = (members.data ?? [])
    .filter(({ role: memberRole }) => memberRole !== ProjectRole.Tester)
    .map(({ userId, fullName }) => ({ value: userId, label: fullName }));
  const value = (key: string) => params.get(key) ?? '';
  const search = value('search').trim().toLowerCase();
  const status = value('status') as TicketStatus;
  const priority = value('priority') as TicketPriority;
  const softwareId = value('softwareId');
  const assigneeId = value('assigneeId');
  const filters: TicketFilters = {
    softwareId: softwareNames.has(softwareId) ? softwareId : undefined,
    status: Object.hasOwn(statusLabels, status) ? status : undefined,
    priority: Object.hasOwn(priorityLabels, priority) ? priority : undefined,
    assigneeId: mine
      ? user.id
      : assignees.some(({ value: id }) => id === assigneeId)
        ? assigneeId
        : undefined,
    deadlineFrom: dateFilter(value('deadlineFrom')),
    deadlineTo: dateFilter(value('deadlineTo')),
  };
  const waitingForOptions =
    (softwareId && software.isPending) ||
    (!mine && assigneeId && members.isPending);
  const hasActiveFilters =
    search ||
    filters.softwareId ||
    filters.status ||
    filters.priority ||
    (!mine && filters.assigneeId) ||
    filters.deadlineFrom ||
    filters.deadlineTo;
  const invalidRange = Boolean(
    filters.deadlineFrom &&
    filters.deadlineTo &&
    filters.deadlineFrom > filters.deadlineTo,
  );
  const tickets = useQuery({
    ...ticketsQuery(project.id, filters),
    enabled: !invalidRange && !waitingForOptions,
  });
  const projectTickets = useQuery({
    ...ticketsQuery(project.id),
    enabled: !mine,
  });
  const rows = (tickets.data ?? [])
    .filter(({ description }) => description.toLowerCase().includes(search))
    .sort((first, second) => second.createdAt.localeCompare(first.createdAt));
  const failed = [tickets, software, members].find(
    (query) => query.isError && !query.data,
  );
  const selectFilter = (key: string, nextValue: string) => {
    const next = new URLSearchParams(params);
    if (nextValue) next.set(key, nextValue);
    else next.delete(key);
    setParams(next, { replace: true, flushSync: true });
  };

  return (
    <div className={styles.page}>
      <WorkspaceHeading
        title={mine ? 'Мои задачи' : 'Тикеты проекта'}
        context={
          <>
            <Link to="/projects" aria-label="К проектам">
              Проекты
            </Link>
            <span aria-hidden="true"> / </span>
            {project.name}
          </>
        }
        action={
          !mine &&
          canCreate && (
            <Button
              startIcon={<Plus size={18} />}
              disabled={softwareOptions.length === 0}
              onClick={() => setCreating(true)}
            >
              Создать тикет
            </Button>
          )
        }
      />
      {!mine && canCreate && software.data?.length === 0 && (
        <Alert severity="info">
          В проекте пока нет ПО. Добавить его может администратор.
        </Alert>
      )}
      <section className={styles.filterPanel} aria-labelledby="ticket-filters">
        <div className={styles.filterHeader}>
          <h2 id="ticket-filters" className={styles.filterTitle}>
            <span className={styles.filterIcon}>
              <WorkspaceIcon name="filter" />
            </span>
            Поиск и фильтры
          </h2>
          <SearchInput
            className={styles.search}
            placeholder="Поиск по описанию"
            slotProps={{ htmlInput: { 'aria-label': 'Поиск по описанию' } }}
            value={value('search')}
            onChange={(event) => selectFilter('search', event.target.value)}
          />
        </div>
        <div className={styles.filters} data-mine={mine}>
          <Select
            id="filter-software"
            label="ПО"
            showEmptyValue
            value={filters.softwareId ?? ''}
            options={[all('Любое ПО'), ...softwareOptions]}
            onChange={(event) => selectFilter('softwareId', event.target.value)}
          />
          <Select
            id="filter-status"
            label="Статус"
            showEmptyValue
            value={filters.status ?? ''}
            options={[all('Все статусы'), ...statusOptions]}
            onChange={(event) => selectFilter('status', event.target.value)}
          />
          <Select
            id="filter-priority"
            label="Приоритет"
            showEmptyValue
            value={filters.priority ?? ''}
            options={[all('Все приоритеты'), ...priorityOptions]}
            onChange={(event) => selectFilter('priority', event.target.value)}
          />
          {!mine && (
            <Select
              id="filter-assignee"
              label="Ответственный"
              showEmptyValue
              value={filters.assigneeId ?? ''}
              options={[all('Все исполнители'), ...assignees]}
              onChange={(event) =>
                selectFilter('assigneeId', event.target.value)
              }
            />
          )}
          <Input
            type="date"
            label="Дедлайн с"
            value={filters.deadlineFrom ?? ''}
            slotProps={{ inputLabel: { shrink: true } }}
            onChange={(event) =>
              selectFilter('deadlineFrom', event.target.value)
            }
          />
          <Input
            type="date"
            label="Дедлайн по"
            value={filters.deadlineTo ?? ''}
            slotProps={{ inputLabel: { shrink: true } }}
            onChange={(event) => selectFilter('deadlineTo', event.target.value)}
          />
        </div>
        {params.size > 0 && (
          <Button
            className={styles.reset}
            variant="outlined"
            onClick={() => setParams({}, { replace: true, flushSync: true })}
          >
            Сбросить
          </Button>
        )}
      </section>
      <WorkspaceTable
        title={mine ? 'Назначенные мне тикеты' : 'Все тикеты'}
        summary={
          !mine && (
            <div className={styles.summary}>
              <span className={styles.summaryLabel}>По проекту</span>
              <dl className={styles.metrics} aria-label="Тикеты по статусам">
                {summary.map(({ status: summaryStatus, label }) => (
                  <div className={styles.metric} key={summaryStatus}>
                    <dt>
                      <TicketStatusBadge
                        status={summaryStatus}
                        label={label}
                        compact
                      />
                    </dt>
                    <dd className={styles.metricValue}>
                      {projectTickets.data?.filter(
                        (ticket) => ticket.status === summaryStatus,
                      ).length ?? '—'}
                    </dd>
                  </div>
                ))}
              </dl>
            </div>
          )
        }
        columns={[
          { label: 'Описание / ПО' },
          { label: 'Приоритет', width: '15%' },
          { label: 'Ответственный', width: '20%' },
          { label: 'Дедлайн', width: '14%', align: 'center' },
          { label: 'Статус', width: '17%' },
        ]}
        count={rows.length}
        pending={
          !invalidRange &&
          !failed &&
          (tickets.isPending || software.isPending || members.isPending)
        }
        error={
          invalidRange
            ? 'Начало диапазона дедлайнов не может быть позже конца.'
            : failed
              ? 'Не удалось загрузить данные проекта.'
              : undefined
        }
        onRetry={
          failed && !invalidRange ? () => void failed.refetch() : undefined
        }
        empty={
          hasActiveFilters
            ? 'По этим фильтрам тикеты не найдены.'
            : mine
              ? 'Вам пока не назначены тикеты.'
              : 'В проекте пока нет тикетов.'
        }
      >
        {rows.map((ticket) => (
          <TableRow key={ticket.id} hover>
            <TableCell>
              <Link
                className={styles.description}
                to={`/projects/${project.id}/tickets/${ticket.id}`}
                state={{ returnTo: `${location.pathname}${location.search}` }}
              >
                {ticket.description}
              </Link>
              <div className={styles.software}>
                {softwareNames.get(ticket.softwareId) ?? 'ПО не найдено'}
              </div>
            </TableCell>
            <TableCell>
              {ticket.priority ? priorityLabels[ticket.priority] : '—'}
            </TableCell>
            <TableCell>{ticket.assigneeFullName ?? '—'}</TableCell>
            <TableCell className={styles.date} align="center">
              {formatDate(ticket.deadline)}
            </TableCell>
            <TableCell>
              <TicketStatusBadge status={ticket.status} />
            </TableCell>
          </TableRow>
        ))}
      </WorkspaceTable>
      {creating && canCreate && (
        <CreateTicketDialog
          projectId={project.id}
          softwareOptions={softwareOptions}
          onClose={() => setCreating(false)}
        />
      )}
    </div>
  );
};
