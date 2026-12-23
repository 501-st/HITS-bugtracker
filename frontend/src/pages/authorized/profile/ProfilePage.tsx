import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Pencil, UserRound } from 'lucide-react';
import { useState } from 'react';
import { useOutletContext } from 'react-router-dom';
import { sessionKey } from '../../../api/auth';
import type { CurrentUserResponseDto } from '../../../api/auth';
import { editUser, usersQuery } from '../../../api/users';
import { formatDate } from '../../../shared/helpers/dates';
import { fieldValue, userMutationError } from '../../../shared/helpers/forms';
import { Button } from '../../../shared/ui/Button';
import { EditDialog } from '../../../shared/ui/EditDialog';
import { Input } from '../../../shared/ui/Input';
import { WorkspaceHeading } from '../../../shared/ui/Workspace';
import styles from './ProfilePage.module.css';

export const ProfilePage = () => {
  const user = useOutletContext<CurrentUserResponseDto>();
  const client = useQueryClient();
  const [editing, setEditing] = useState(false);
  const [invalid, setInvalid] = useState(false);
  const save = useMutation({
    mutationFn: (form: FormData) =>
      editUser(user.id, {
        fullName: fieldValue(form, 'fullName'),
        email: fieldValue(form, 'email'),
      }),
    onSuccess: (updated) => {
      client.setQueryData(sessionKey, { ...user, ...updated });
      void client.invalidateQueries({ queryKey: usersQuery.queryKey });
      void client.invalidateQueries({
        predicate: ({ queryKey: [scope, , resource] }) =>
          scope === 'projects' &&
          (resource === 'members' ||
            resource === 'tickets' ||
            resource === 'ticket' ||
            resource === 'fix-plan'),
      });
      setEditing(false);
    },
  });
  const details = [
    ['Имя', user.fullName],
    ['Логин', user.userName],
    ['Электронная почта', user.email ?? '—'],
    ['Дата создания', formatDate(user.createdAt)],
  ];

  return (
    <div className={styles.page}>
      <WorkspaceHeading
        title="Мой профиль"
        action={
          <Button
            startIcon={<Pencil size={17} />}
            onClick={() => {
              save.reset();
              setInvalid(false);
              setEditing(true);
            }}
          >
            Изменить профиль
          </Button>
        }
      />
      <div className={styles.panel}>
        <div className={styles.header}>
          <div className={styles.icon}>
            <UserRound size={24} />
          </div>
          <div className={styles.name}>{user.fullName}</div>
        </div>
        {details.map(([label, value]) => (
          <div className={styles.row} key={label}>
            <div className={styles.label}>{label}</div>
            <div>{value}</div>
          </div>
        ))}
      </div>
      {editing && (
        <EditDialog
          title="Изменить профиль"
          confirm="Сохранить"
          onClose={() => setEditing(false)}
          onSubmit={(form) => {
            const valid = Boolean(fieldValue(form, 'fullName'));
            setInvalid(!valid);
            if (valid) save.mutate(form);
          }}
          busy={save.isPending}
          error={invalid ? 'Введите имя.' : userMutationError(save.error)}
        >
          <Input
            name="fullName"
            label="Имя"
            required
            autoFocus
            defaultValue={user.fullName}
            maxLength={200}
          />
          <Input
            name="email"
            label="Электронная почта"
            type="email"
            required
            maxLength={256}
            defaultValue={user.email ?? ''}
          />
        </EditDialog>
      )}
    </div>
  );
};
