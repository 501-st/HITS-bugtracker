import { TableCell, TableRow } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus } from 'lucide-react';
import { useState } from 'react';
import {
  deleteSoftware,
  saveSoftware,
  softwareQuery,
} from '../../../api/software';
import type { SoftwareResponseDto } from '../../../api/software';
import { useProjectWorkspace } from '../../../components/ProjectLayout/useProjectWorkspace';
import { formatDate } from '../../../shared/helpers/dates';
import { CrudAction, mutationError } from '../../../shared/helpers/forms';
import { Button } from '../../../shared/ui/Button';
import { EditDialog, NameDialog } from '../../../shared/ui/EditDialog';
import {
  RowActions,
  WorkspaceHeading,
  WorkspaceSearch,
  WorkspaceTable,
} from '../../../shared/ui/Workspace';
import { WorkspaceIcon } from '../../../shared/ui/WorkspaceIcon';
import styles from './SoftwarePage.module.css';

type SoftwareEditor =
  | { kind: CrudAction.Create }
  | { kind: CrudAction.Edit | CrudAction.Delete; item: SoftwareResponseDto };

export const SoftwarePage = () => {
  const { project, admin } = useProjectWorkspace();
  const query = softwareQuery(project.id);
  const software = useQuery(query);
  const client = useQueryClient();
  const [search, setSearch] = useState('');
  const [editor, setEditor] = useState<SoftwareEditor>();
  const mutation = useMutation({
    mutationFn: async (name: string) => {
      if (editor?.kind === CrudAction.Delete)
        await deleteSoftware(project.id, editor.item.id);
      else
        await saveSoftware(
          project.id,
          name,
          editor?.kind === CrudAction.Edit ? editor.item.id : undefined,
        );
    },
    onSuccess: () => {
      void client.invalidateQueries({
        queryKey:
          editor?.kind === CrudAction.Delete
            ? ['projects', project.id]
            : query.queryKey,
      });
      setEditor(undefined);
    },
  });
  const open = (next: SoftwareEditor) => {
    mutation.reset();
    setEditor(next);
  };
  const close = () => setEditor(undefined);
  const rows = (software.data ?? []).filter(({ name }) =>
    name.toLowerCase().includes(search.trim().toLowerCase()),
  );

  return (
    <div className={styles.page}>
      <WorkspaceHeading
        title="ПО проекта"
        context={project.name}
        action={
          admin && (
            <Button
              startIcon={<Plus size={18} />}
              onClick={() => open({ kind: CrudAction.Create })}
            >
              Добавить ПО
            </Button>
          )
        }
      />
      <WorkspaceSearch
        label="Поиск по названию"
        value={search}
        onChange={(event) => setSearch(event.target.value)}
      />
      <WorkspaceTable
        title="Программное обеспечение"
        columns={[
          { label: 'Название' },
          { label: 'Создано', width: 144 },
          ...(admin ? [{ label: 'Действия', width: 112 }] : []),
        ]}
        count={rows.length}
        pending={software.isPending}
        error={
          software.isError && !software.data
            ? 'Не удалось загрузить ПО.'
            : undefined
        }
        onRetry={() => void software.refetch()}
        empty={search.trim() ? 'ПО не найдено.' : 'В проекте пока нет ПО.'}
      >
        {rows.map((item) => (
          <TableRow key={item.id} hover>
            <TableCell>
              <div className={styles.item}>
                <span className={styles.icon}>
                  <WorkspaceIcon name="terminal" />
                </span>
                {item.name}
              </div>
            </TableCell>
            <TableCell className={styles.date}>
              {formatDate(item.createdAt)}
            </TableCell>
            {admin && (
              <TableCell>
                <RowActions
                  item={item.name}
                  onEdit={() => open({ kind: CrudAction.Edit, item })}
                  onRemove={() => open({ kind: CrudAction.Delete, item })}
                />
              </TableCell>
            )}
          </TableRow>
        ))}
      </WorkspaceTable>
      {editor?.kind === CrudAction.Delete ? (
        <EditDialog
          title="Удалить ПО?"
          confirm="Удалить"
          onClose={close}
          onSubmit={() => mutation.mutate('')}
          danger
          busy={mutation.isPending}
          error={mutationError(mutation.error, 'Не удалось удалить ПО.')}
        >
          <div>
            <strong>{editor.item.name}</strong>
          </div>
          <div>
            Тикеты этого ПО и связанные с ними комментарии будут удалены.
          </div>
        </EditDialog>
      ) : (
        editor && (
          <NameDialog
            title={
              editor.kind === CrudAction.Create ? 'Добавить ПО' : 'Изменить ПО'
            }
            confirm={
              editor.kind === CrudAction.Create ? 'Добавить' : 'Сохранить'
            }
            label="Название ПО"
            initial={editor.kind === CrudAction.Edit ? editor.item.name : ''}
            onClose={close}
            onSave={mutation.mutate}
            busy={mutation.isPending}
            error={mutationError(mutation.error)}
          />
        )
      )}
    </div>
  );
};
