import { TableCell, TableRow } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus } from 'lucide-react';
import { useState } from 'react';
import { Link, useOutletContext } from 'react-router-dom';
import { SystemRole } from '../../../api/auth';
import type { CurrentUserResponseDto } from '../../../api/auth';
import {
  deleteProject,
  projectsQuery,
  saveProject,
} from '../../../api/projects';
import type { ProjectResponseDto } from '../../../api/projects';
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
import styles from './ProjectsPage.module.css';

type ProjectEditor =
  | { kind: CrudAction.Create }
  | { kind: CrudAction.Edit | CrudAction.Delete; project: ProjectResponseDto };

export const ProjectsPage = () => {
  const user = useOutletContext<CurrentUserResponseDto>();
  const admin = user.roles.includes(SystemRole.Admin);
  const projects = useQuery(projectsQuery);
  const queryClient = useQueryClient();
  const [search, setSearch] = useState('');
  const [editor, setEditor] = useState<ProjectEditor>();
  const save = useMutation({
    mutationFn: async (name: string) => {
      if (editor?.kind === CrudAction.Delete) {
        await deleteProject(editor.project.id);
        queryClient.removeQueries({
          queryKey: ['projects', editor.project.id],
        });
      } else {
        await saveProject(
          name,
          editor?.kind === CrudAction.Edit ? editor.project.id : undefined,
        );
      }
    },
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: projectsQuery.queryKey,
        exact: true,
      });
      setEditor(undefined);
    },
  });
  
  const open = (next: ProjectEditor) => {
    save.reset();
    setEditor(next);
  };
  const close = () => setEditor(undefined);

  const visible = (projects.data ?? []).filter(({ name }) =>
    name.toLowerCase().includes(search.trim().toLowerCase()),
  );

  return (
    <div className={styles.page}>
      <WorkspaceHeading
        title={admin ? 'Все проекты' : 'Мои проекты'}
        action={
          admin && (
            <Button
              startIcon={<Plus size={18} />}
              onClick={() => open({ kind: CrudAction.Create })}
            >
              Создать проект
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
        title="Проекты"
        columns={[
          { label: 'Название' },
          { label: 'Создан', width: 144 },
          ...(admin ? [{ label: 'Действия', width: 112 }] : []),
        ]}
        count={visible.length}
        pending={projects.isPending}
        error={
          projects.isError && !projects.data
            ? 'Не удалось загрузить проекты.'
            : undefined
        }
        onRetry={() => void projects.refetch()}
        empty={
          search.trim() ? 'Проекты не найдены.' : 'Нет доступных проектов.'
        }
      >
        {visible.map((project) => (
          <TableRow key={project.id} hover>
            <TableCell>
              <Link
                to={`/projects/${project.id}/tickets`}
                className={styles.projectLink}
              >
                <div className={styles.projectIcon}>
                  <WorkspaceIcon name="folder" />
                </div>
                {project.name}
              </Link>
            </TableCell>
            <TableCell className={styles.date}>
              {formatDate(project.createdAt)}
            </TableCell>
            {admin && (
              <TableCell>
                <RowActions
                  item={project.name}
                  onEdit={() => open({ kind: CrudAction.Edit, project })}
                  onRemove={() => open({ kind: CrudAction.Delete, project })}
                />
              </TableCell>
            )}
          </TableRow>
        ))}
      </WorkspaceTable>
      {editor?.kind === CrudAction.Delete ? (
        <EditDialog
          title="Удалить проект?"
          confirm="Удалить"
          onClose={close}
          onSubmit={() => save.mutate('')}
          danger
          busy={save.isPending}
          error={mutationError(save.error, 'Не удалось удалить проект.')}
        >
          <div>
            <strong>{editor.project.name}</strong>
          </div>
          <div>
            Тикеты, комментарии, ПО, участники и план будут удалены. Это
            действие нельзя отменить.
          </div>
        </EditDialog>
      ) : (
        editor && (
          <NameDialog
            title={
              editor.kind === CrudAction.Create
                ? 'Создать проект'
                : 'Изменить проект'
            }
            confirm={
              editor.kind === CrudAction.Create ? 'Создать' : 'Сохранить'
            }
            label="Название проекта"
            initial={editor.kind === CrudAction.Edit ? editor.project.name : ''}
            onClose={close}
            onSave={save.mutate}
            busy={save.isPending}
            error={mutationError(save.error)}
          />
        )
      )}
    </div>
  );
};
