import { Checkbox, TableCell, TableRow } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Pencil } from 'lucide-react';
import { Fragment, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { fixPlanQuery, saveFixPlan } from '../../../api/fixPlan';
import type { FixPlanResponse } from '../../../api/fixPlan';
import { membersQuery, ProjectRole } from '../../../api/members';
import { softwareQuery } from '../../../api/software';
import { ticketsQuery } from '../../../api/tickets';
import { useProjectWorkspace } from '../../../components/ProjectLayout/useProjectWorkspace';
import { formatDate } from '../../../shared/helpers/dates';
import { mutationError } from '../../../shared/helpers/forms';
import { priorityLabels } from '../../../shared/helpers/ticketLabels';
import { Button } from '../../../shared/ui/Button';
import { EditDialog } from '../../../shared/ui/EditDialog';
import { SearchInput } from '../../../shared/ui/Input';
import { Textarea } from '../../../shared/ui/Textarea';
import { TicketStatusBadge } from '../../../shared/ui/TicketStatusBadge';
import { WorkspaceHeading, WorkspaceTable } from '../../../shared/ui/Workspace';
import styles from './FixPlanPage.module.css';

const FixPlanDialog = ({
  plan,
  onClose,
}: {
  plan: FixPlanResponse;
  onClose: () => void;
}) => {
  const { projectId } = plan;
  const tickets = useQuery(ticketsQuery(projectId));
  const client = useQueryClient();
  const [search, setSearch] = useState('');
  const [draft, setDraft] = useState(
    () =>
      new Map<string, { included: boolean; reason: string }>(
        plan.groups.flatMap(({ items }) =>
          items.map(
            ({ ticket, reason }) =>
              [ticket.id, { included: true, reason: reason ?? '' }] as const,
          ),
        ),
      ),
  );
  const selected = Array.from(draft).filter(([, item]) => item.included);
  const save = useMutation({
    mutationFn: () =>
      saveFixPlan(
        projectId,
        selected.map(([ticketId, { reason }]) => ({
          ticketId,
          reason: reason.trim() || null,
        })),
      ),
    onSuccess: (updated) => {
      client.setQueryData(fixPlanQuery(projectId).queryKey, updated);
      onClose();
    },
  });
  const toggle = (id: string, checked: boolean) =>
    setDraft((previous) =>
      new Map(previous).set(id, {
        included: checked,
        reason: previous.get(id)?.reason ?? '',
      }),
    );
  const setReason = (id: string, reason: string) =>
    setDraft((previous) => {
      const item = previous.get(id);
      return item ? new Map(previous).set(id, { ...item, reason }) : previous;
    });
  const rows = (tickets.data ?? []).filter(({ description }) =>
    description.toLowerCase().includes(search.trim().toLowerCase()),
  );

  return (
    <EditDialog
      title="Изменить план исправлений"
      confirm="Сохранить"
      onClose={onClose}
      onSubmit={() => save.mutate()}
      busy={save.isPending}
      disabled={!tickets.data}
      error={mutationError(save.error, 'Не удалось сохранить план.')}
      wide
      contentClassName={styles.editorContent}
    >
      <div className={styles.editorToolbar}>
        <SearchInput
          placeholder="Поиск тикетов по описанию"
          slotProps={{
            htmlInput: { 'aria-label': 'Поиск тикетов по описанию' },
          }}
          value={search}
          onChange={(event) => setSearch(event.target.value)}
        />
        <span className={styles.caption}>
          Выбрано {selected.length} из {tickets.data?.length ?? '—'}
        </span>
      </div>
      <WorkspaceTable
        title="Тикеты для плана"
        scrollable
        columns={[
          { label: 'В плане', width: 96, align: 'center' },
          { label: 'Тикет' },
          { label: 'Приоритет', width: 130 },
          { label: 'Причина включения', width: '38%' },
        ]}
        count={rows.length}
        pending={tickets.isPending}
        error={
          tickets.isError && !tickets.data
            ? 'Не удалось загрузить тикеты.'
            : undefined
        }
        onRetry={() => void tickets.refetch()}
        empty={search ? 'Тикеты не найдены.' : 'В проекте пока нет тикетов.'}
      >
        {rows.map((ticket) => (
          <TableRow key={ticket.id} className={styles.editorRow} hover>
            <TableCell padding="checkbox" align="center">
              <Checkbox
                checked={draft.get(ticket.id)?.included ?? false}
                onChange={(_, checked) => toggle(ticket.id, checked)}
                slotProps={{
                  input: {
                    'aria-label': `Включить в план: ${ticket.description}`,
                  },
                }}
              />
            </TableCell>
            <TableCell className={styles.ticketCell}>
              <div className={styles.editorTicketTitle}>
                {ticket.description}
              </div>
              <TicketStatusBadge status={ticket.status} />
            </TableCell>
            <TableCell>
              {ticket.priority ? priorityLabels[ticket.priority] : '—'}
            </TableCell>
            <TableCell className={styles.reasonCell}>
              {draft.get(ticket.id)?.included ? (
                <Textarea
                  placeholder="Причина"
                  slotProps={{ htmlInput: { 'aria-label': 'Причина' } }}
                  minRows={1}
                  maxRows={1}
                  value={draft.get(ticket.id)?.reason}
                  onChange={(event) => setReason(ticket.id, event.target.value)}
                  maxLength={1000}
                />
              ) : (
                '—'
              )}
            </TableCell>
          </TableRow>
        ))}
      </WorkspaceTable>
    </EditDialog>
  );
};

export const FixPlanPage = () => {
  const { project, user } = useProjectWorkspace();
  const location = useLocation();
  const plan = useQuery(fixPlanQuery(project.id));
  const members = useQuery(membersQuery(project.id));
  const software = useQuery(softwareQuery(project.id));
  const [editing, setEditing] = useState(false);
  const canEdit = members.data?.some(
    ({ userId, role }) => userId === user.id && role === ProjectRole.TeamLead,
  );
  const groups = plan.data?.groups ?? [];
  const softwareNames = new Map(
    software.data?.map(({ id, name }) => [id, name]),
  );
  const failed = [plan, members, software].find(
    (query) => query.isError && !query.data,
  );

  return (
    <div className={styles.page}>
      <WorkspaceHeading
        title="План исправлений"
        context={project.name}
        action={
          canEdit &&
          plan.data && (
            <Button
              startIcon={<Pencil size={16} />}
              onClick={() => setEditing(true)}
            >
              Изменить план
            </Button>
          )
        }
      />
      <WorkspaceTable
        title="Тикеты в плане"
        columns={[
          { label: 'Тикет / ПО' },
          { label: 'Причина включения', width: '38%' },
          { label: 'Дедлайн', width: 128, align: 'center' },
        ]}
        count={groups.reduce((total, { items }) => total + items.length, 0)}
        pending={
          !failed && (plan.isPending || members.isPending || software.isPending)
        }
        error={failed ? 'Не удалось загрузить план исправлений.' : undefined}
        onRetry={failed ? () => void failed.refetch() : undefined}
        empty="В план пока не добавлены тикеты."
      >
        {groups.map(({ priority, items }) => (
          <Fragment key={priority ?? 'none'}>
            <TableRow>
              <TableCell
                colSpan={3}
                className={styles.group}
                title={priority ? undefined : 'Без приоритета'}
              >
                {priority ? `${priorityLabels[priority]} приоритет` : '—'}
              </TableCell>
            </TableRow>
            {items.map(({ ticket, reason }) => (
              <TableRow key={ticket.id}>
                <TableCell className={styles.ticketCell}>
                  <Link
                    className={styles.link}
                    to={`/projects/${project.id}/tickets/${ticket.id}`}
                    state={{ returnTo: location.pathname }}
                  >
                    {ticket.description}
                  </Link>
                  <div className={styles.ticketMeta}>
                    <span className={styles.caption}>
                      {softwareNames.get(ticket.softwareId) ?? 'ПО не найдено'}
                    </span>
                    <TicketStatusBadge status={ticket.status} />
                  </div>
                </TableCell>
                <TableCell className={styles.reason}>{reason || '—'}</TableCell>
                <TableCell className={styles.date} align="center">
                  {formatDate(ticket.deadline)}
                </TableCell>
              </TableRow>
            ))}
          </Fragment>
        ))}
      </WorkspaceTable>
      {editing && canEdit && plan.data && (
        <FixPlanDialog plan={plan.data} onClose={() => setEditing(false)} />
      )}
    </div>
  );
};
