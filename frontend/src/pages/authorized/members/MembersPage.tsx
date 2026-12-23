import { Chip, TableCell, TableRow } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { UserPlus } from 'lucide-react';
import { useState } from 'react';
import {
  membersQuery,
  ProjectRole,
  removeMember,
  saveMember,
} from '../../../api/members';
import type { MembershipResponseDto } from '../../../api/members';
import { usersQuery } from '../../../api/users';
import { useProjectWorkspace } from '../../../components/ProjectLayout/useProjectWorkspace';
import { formatDate } from '../../../shared/helpers/dates';
import {
  CrudAction,
  fieldValue,
  mutationError,
} from '../../../shared/helpers/forms';
import { roleLabels, roleOptions } from '../../../shared/helpers/projectRoles';
import { Button } from '../../../shared/ui/Button';
import { EditDialog } from '../../../shared/ui/EditDialog';
import { SearchInput } from '../../../shared/ui/Input';
import { Loader, QueryError } from '../../../shared/ui/QueryState';
import { Select } from '../../../shared/ui/Select';
import {
  RowActions,
  WorkspaceHeading,
  WorkspaceTable,
} from '../../../shared/ui/Workspace';
import styles from './MembersPage.module.css';

type MemberEditor =
  | { kind: CrudAction.Create }
  | {
      kind: CrudAction.Edit | CrudAction.Delete;
      member: MembershipResponseDto;
    };

export const MembersPage = () => {
  const { project, user, admin } = useProjectWorkspace();
  const members = useQuery(membersQuery(project.id));
  const client = useQueryClient();
  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [editor, setEditor] = useState<MemberEditor>();
  const users = useQuery({
    ...usersQuery,
    enabled: admin && editor?.kind === CrudAction.Create,
  });
  const mutation = useMutation({
    mutationFn: async (form: FormData) => {
      if (!editor) return;
      if (editor.kind === CrudAction.Delete)
        await removeMember(project.id, editor.member.userId);
      else
        await saveMember(
          project.id,
          editor.kind === CrudAction.Edit
            ? editor.member.userId
            : fieldValue(form, 'userId'),
          fieldValue(form, 'role') as ProjectRole,
          editor.kind === CrudAction.Edit,
        );
    },
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: ['projects', project.id] });
      setEditor(undefined);
    },
  });
  const open = (next: MemberEditor) => {
    mutation.reset();
    setEditor(next);
  };
  const close = () => setEditor(undefined);
  const rows = (members.data ?? []).filter(
    ({ fullName, userName, email, role }) =>
      (!roleFilter || roleFilter === role) &&
      `${fullName} ${userName} ${email ?? ''}`
        .toLowerCase()
        .includes(search.trim().toLowerCase()),
  );
  const memberIds = new Set(members.data?.map(({ userId }) => userId));
  const eligible = (users.data ?? [])
    .filter(({ id }) => !memberIds.has(id))
    .map(({ id, fullName, userName }) => ({
      value: id,
      label: `${fullName} (${userName})`,
    }));

  return (
    <div className={styles.page}>
      <WorkspaceHeading
        title="Участники проекта"
        context={project.name}
        action={
          admin && (
            <Button
              startIcon={<UserPlus size={18} />}
              disabled={!members.data}
              onClick={() => open({ kind: CrudAction.Create })}
            >
              Добавить участника
            </Button>
          )
        }
      />
      <div className={styles.filters}>
        <SearchInput
          label="Имя, логин или почта"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
        />
        <Select
          id="member-filter-role"
          label="Роль"
          showEmptyValue
          options={[{ value: '', label: 'Все роли' }, ...roleOptions]}
          value={roleFilter}
          onChange={(event) => setRoleFilter(event.target.value)}
        />
      </div>
      <WorkspaceTable
        title="Участники"
        columns={[
          { label: 'Участник' },
          { label: 'Почта' },
          { label: 'Роль в проекте', width: 156 },
          { label: 'В проекте с', width: 128 },
          ...(admin ? [{ label: 'Действия', width: 112 }] : []),
        ]}
        count={rows.length}
        pending={members.isPending}
        error={
          members.isError && !members.data
            ? 'Не удалось загрузить участников.'
            : undefined
        }
        onRetry={() => void members.refetch()}
        empty={
          search || roleFilter
            ? 'Участники не найдены.'
            : 'В проекте пока нет участников.'
        }
      >
        {rows.map((member) => (
          <TableRow
            key={member.userId}
            hover
            selected={member.userId === user.id}
          >
            <TableCell>
              <div className={styles.name}>
                {member.fullName}
                {member.userId === user.id && (
                  <span className={styles.self}> (вы)</span>
                )}
              </div>
              <div className={styles.login}>{member.userName}</div>
            </TableCell>
            <TableCell>{member.email ?? '—'}</TableCell>
            <TableCell>
              <Chip
                size="small"
                label={roleLabels[member.role]}
                color={
                  member.role === ProjectRole.TeamLead
                    ? 'primary'
                    : member.role === ProjectRole.Developer
                      ? 'success'
                      : 'secondary'
                }
                variant="outlined"
              />
            </TableCell>
            <TableCell className={styles.date}>
              {formatDate(member.createdAt)}
            </TableCell>
            {admin && (
              <TableCell>
                <RowActions
                  item={member.fullName}
                  editLabel="Сменить роль"
                  removeLabel="Исключить"
                  onEdit={() => open({ kind: CrudAction.Edit, member })}
                  onRemove={() => open({ kind: CrudAction.Delete, member })}
                />
              </TableCell>
            )}
          </TableRow>
        ))}
      </WorkspaceTable>
      {editor?.kind === CrudAction.Delete ? (
        <EditDialog
          title="Исключить участника?"
          confirm="Исключить"
          onClose={close}
          onSubmit={mutation.mutate}
          busy={mutation.isPending}
          error={mutationError(
            mutation.error,
            'Не удалось исключить участника.',
          )}
          danger
        >
          <div>
            <strong>{editor.member.fullName}</strong>
          </div>
          <div>
            Пользователь потеряет доступ к проекту как участник. Его тикеты
            останутся без исполнителя.
          </div>
        </EditDialog>
      ) : (
        editor && (
          <EditDialog
            title={
              editor.kind === CrudAction.Create
                ? 'Добавить участника'
                : 'Сменить роль'
            }
            confirm={
              editor.kind === CrudAction.Create ? 'Добавить' : 'Сохранить'
            }
            onClose={close}
            onSubmit={mutation.mutate}
            busy={mutation.isPending}
            disabled={
              editor.kind === CrudAction.Create && eligible.length === 0
            }
            error={mutationError(mutation.error)}
          >
            {editor.kind === CrudAction.Edit ? (
              <strong>{editor.member.fullName}</strong>
            ) : users.isPending ? (
              <Loader />
            ) : users.isError && !users.data ? (
              <QueryError
                message="Не удалось загрузить пользователей."
                onRetry={() => void users.refetch()}
              />
            ) : eligible.length === 0 ? (
              <div>Все пользователи уже участвуют в проекте.</div>
            ) : (
              <Select
                id="member-user"
                label="Пользователь"
                name="userId"
                options={eligible}
                defaultValue=""
                required
              />
            )}
            {(editor.kind === CrudAction.Edit || eligible.length > 0) && (
              <Select
                id="member-role"
                label="Роль в проекте"
                name="role"
                options={roleOptions}
                defaultValue={
                  editor.kind === CrudAction.Edit
                    ? editor.member.role
                    : ProjectRole.Tester
                }
                required
              />
            )}
          </EditDialog>
        )
      )}
    </div>
  );
};
