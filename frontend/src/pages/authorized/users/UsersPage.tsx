import { TableCell, TableRow } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { UserPlus } from 'lucide-react';
import { useState } from 'react';
import { useOutletContext } from 'react-router-dom';
import { sessionKey, SystemRole } from '../../../api/auth';
import type { CurrentUserResponseDto } from '../../../api/auth';
import {
  createUser,
  deleteUser,
  editUser,
  usersQuery,
} from '../../../api/users';
import type { UserResponseDto } from '../../../api/users';
import { formatDate } from '../../../shared/helpers/dates';
import {
  CrudAction,
  fieldValue,
  mutationError,
  userMutationError,
} from '../../../shared/helpers/forms';
import { Button } from '../../../shared/ui/Button';
import { EditDialog } from '../../../shared/ui/EditDialog';
import { Input } from '../../../shared/ui/Input';
import { QueryError } from '../../../shared/ui/QueryState';
import {
  RowActions,
  WorkspaceHeading,
  WorkspaceSearch,
  WorkspaceTable,
} from '../../../shared/ui/Workspace';
import styles from './UsersPage.module.css';

type UserEditor =
  | { kind: CrudAction.Create }
  | { kind: CrudAction.Edit | CrudAction.Delete; user: UserResponseDto };

export const UsersPage = () => {
  const currentUser = useOutletContext<CurrentUserResponseDto>();
  const admin = currentUser.roles.includes(SystemRole.Admin);
  const users = useQuery({ ...usersQuery, enabled: admin });
  const client = useQueryClient();
  const [search, setSearch] = useState('');
  const [editor, setEditor] = useState<UserEditor>();
  const [invalid, setInvalid] = useState(false);
  const mutation = useMutation({
    mutationFn: async (form: FormData) => {
      if (!editor) return;
      if (editor.kind === CrudAction.Delete) {
        await deleteUser(editor.user.id);
        return;
      }
      const input = {
        fullName: fieldValue(form, 'fullName'),
        email: fieldValue(form, 'email'),
      };
      if (editor.kind === CrudAction.Edit)
        return editUser(editor.user.id, input);
      return createUser({
        ...input,
        userName: fieldValue(form, 'userName'),
        password: String(form.get('password') ?? ''),
      });
    },
    onSuccess: (updated) => {
      if (updated?.id === currentUser.id)
        client.setQueryData(sessionKey, { ...currentUser, ...updated });
      void client.invalidateQueries({ queryKey: usersQuery.queryKey });
      if (editor?.kind !== CrudAction.Create)
        void client.invalidateQueries({ queryKey: ['projects'] });
      setEditor(undefined);
    },
  });
  const open = (next: UserEditor) => {
    mutation.reset();
    setInvalid(false);
    setEditor(next);
  };
  const close = () => setEditor(undefined);
  const submit = (form: FormData) => {
    const invalidInput =
      !fieldValue(form, 'fullName') ||
      (editor?.kind === CrudAction.Create && !fieldValue(form, 'userName'));
    setInvalid(invalidInput);
    if (!invalidInput) mutation.mutate(form);
  };
  const rows = (users.data ?? []).filter(({ fullName, userName, email }) =>
    `${fullName} ${userName} ${email ?? ''}`
      .toLowerCase()
      .includes(search.trim().toLowerCase()),
  );

  if (!admin)
    return (
      <QueryError message="Только администратор может управлять пользователями." />
    );

  return (
    <div className={styles.page}>
      <WorkspaceHeading
        title="Пользователи системы"
        action={
          <Button
            startIcon={<UserPlus size={18} />}
            onClick={() => open({ kind: CrudAction.Create })}
          >
            Создать пользователя
          </Button>
        }
      />
      <WorkspaceSearch
        label="Имя, логин или почта"
        value={search}
        onChange={(event) => setSearch(event.target.value)}
      />
      <WorkspaceTable
        title="Пользователи"
        columns={[
          { label: 'Имя' },
          { label: 'Логин', width: '17%' },
          { label: 'Электронная почта', width: '30%' },
          { label: 'Создан', width: 128 },
          { label: 'Действия', width: 112 },
        ]}
        count={rows.length}
        pending={users.isPending}
        error={
          users.isError && !users.data
            ? 'Не удалось загрузить пользователей.'
            : undefined
        }
        onRetry={() => void users.refetch()}
        empty={
          search.trim() ? 'Пользователи не найдены.' : 'Нет пользователей.'
        }
      >
        {rows.map((user) => (
          <TableRow key={user.id} hover>
            <TableCell>
              <strong>{user.fullName}</strong>
            </TableCell>
            <TableCell>{user.userName}</TableCell>
            <TableCell>{user.email ?? '—'}</TableCell>
            <TableCell className={styles.date}>
              {formatDate(user.createdAt)}
            </TableCell>
            <TableCell>
              <RowActions
                item={user.fullName}
                onEdit={() => open({ kind: CrudAction.Edit, user })}
                onRemove={
                  user.id !== currentUser.id
                    ? () => open({ kind: CrudAction.Delete, user })
                    : undefined
                }
              />
            </TableCell>
          </TableRow>
        ))}
      </WorkspaceTable>
      {editor?.kind === CrudAction.Delete ? (
        <EditDialog
          title="Удалить пользователя?"
          confirm="Удалить"
          onClose={close}
          onSubmit={mutation.mutate}
          busy={mutation.isPending}
          error={mutationError(
            mutation.error,
            'Не удалось удалить пользователя.',
          )}
          danger
        >
          <div>
            <strong>{editor.user.fullName}</strong>
          </div>
          <div>
            Учётная запись и участие в проектах будут удалены. Тикеты и
            комментарии сохранятся.
          </div>
        </EditDialog>
      ) : (
        editor && (
          <EditDialog
            title={
              editor.kind === CrudAction.Create
                ? 'Создать пользователя'
                : 'Изменить пользователя'
            }
            confirm={
              editor.kind === CrudAction.Create ? 'Создать' : 'Сохранить'
            }
            onClose={close}
            onSubmit={submit}
            busy={mutation.isPending}
            error={
              invalid
                ? 'Имя и логин не могут быть пустыми.'
                : userMutationError(mutation.error)
            }
          >
            <Input
              name="fullName"
              label="Имя"
              autoFocus
              required
              defaultValue={
                editor.kind === CrudAction.Edit ? editor.user.fullName : ''
              }
              maxLength={200}
            />
            {editor.kind === CrudAction.Create && (
              <Input
                name="userName"
                label="Логин"
                required
                autoComplete="off"
                maxLength={100}
              />
            )}
            <Input
              name="email"
              label="Электронная почта"
              type="email"
              required
              maxLength={256}
              defaultValue={
                editor.kind === CrudAction.Edit ? (editor.user.email ?? '') : ''
              }
            />
            {editor.kind === CrudAction.Create && (
              <Input
                name="password"
                label="Пароль"
                type="password"
                autoComplete="new-password"
                required
                helperText="Минимум 8 символов: заглавная и строчная латинские буквы, цифра и спецсимвол."
                slotProps={{ htmlInput: { minLength: 8 } }}
              />
            )}
          </EditDialog>
        )
      )}
    </div>
  );
};
