import { TableCell, TableRow } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { MessageSquarePlus } from 'lucide-react';
import { useState } from 'react';
import {
  commentsQuery,
  deleteComment,
  saveComment,
} from '../../../../api/comments';
import type { CommentResponseDto } from '../../../../api/comments';
import { useProjectWorkspace } from '../../../../components/ProjectLayout/useProjectWorkspace';
import { formatDateTime } from '../../../../shared/helpers/dates';
import { CrudAction, mutationError } from '../../../../shared/helpers/forms';
import { Button } from '../../../../shared/ui/Button';
import { EditDialog } from '../../../../shared/ui/EditDialog';
import { Textarea } from '../../../../shared/ui/Textarea';
import { RowActions, WorkspaceTable } from '../../../../shared/ui/Workspace';
import styles from './TicketComments.module.css';

type CommentEditor =
  | { kind: CrudAction.Create }
  | { kind: CrudAction.Edit | CrudAction.Delete; comment: CommentResponseDto };

export const TicketComments = ({
  ticketId,
  member,
}: {
  ticketId: string;
  member: boolean;
}) => {
  const { project, user, admin } = useProjectWorkspace();
  const query = commentsQuery(project.id, ticketId);
  const comments = useQuery(query);
  const client = useQueryClient();
  const [editor, setEditor] = useState<CommentEditor>();
  const [text, setText] = useState('');
  const mutation = useMutation({
    mutationFn: async () => {
      if (editor?.kind === CrudAction.Delete)
        await deleteComment(project.id, ticketId, editor.comment.id);
      else
        await saveComment(
          project.id,
          ticketId,
          text.trim(),
          editor?.kind === CrudAction.Edit ? editor.comment.id : undefined,
        );
    },
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: query.queryKey, exact: true });
      setEditor(undefined);
    },
  });
  const open = (next: CommentEditor) => {
    mutation.reset();
    setText(next.kind === CrudAction.Edit ? next.comment.text : '');
    setEditor(next);
  };
  const close = () => setEditor(undefined);
  const rows = [...(comments.data ?? [])].sort((first, second) =>
    second.createdAt.localeCompare(first.createdAt),
  );

  return (
    <>
      <WorkspaceTable
        title="Комментарии"
        columns={[
          { label: 'Комментарий' },
          { label: 'Автор', width: '23%' },
          { label: 'Дата и время', width: 178 },
          { label: 'Действия', width: 112 },
        ]}
        count={rows.length}
        pending={comments.isPending}
        error={
          comments.isError && !comments.data
            ? 'Не удалось загрузить комментарии.'
            : undefined
        }
        onRetry={() => void comments.refetch()}
        empty="Пока нет комментариев."
        action={
          member && (
            <Button
              variant="outlined"
              startIcon={<MessageSquarePlus size={17} />}
              onClick={() => open({ kind: CrudAction.Create })}
            >
              Добавить комментарий
            </Button>
          )
        }
      >
        {rows.map((comment) => {
          const own = member && comment.authorId === user.id;
          return (
            <TableRow key={comment.id} hover>
              <TableCell className={styles.comment}>{comment.text}</TableCell>
              <TableCell>
                {comment.authorFullName || 'Удалённый пользователь'}
              </TableCell>
              <TableCell className={styles.date}>
                {formatDateTime(comment.createdAt)}
                {comment.updatedAt && (
                  <div className={styles.updated}>
                    Изменён {formatDateTime(comment.updatedAt)}
                  </div>
                )}
              </TableCell>
              <TableCell>
                <RowActions
                  item={`комментарий пользователя ${comment.authorFullName}`}
                  onEdit={
                    own
                      ? () => open({ kind: CrudAction.Edit, comment })
                      : undefined
                  }
                  onRemove={
                    own || admin
                      ? () => open({ kind: CrudAction.Delete, comment })
                      : undefined
                  }
                />
              </TableCell>
            </TableRow>
          );
        })}
      </WorkspaceTable>
      {editor?.kind === CrudAction.Delete ? (
        <EditDialog
          title="Удалить комментарий?"
          confirm="Удалить"
          onClose={close}
          onSubmit={() => mutation.mutate()}
          busy={mutation.isPending}
          error={mutationError(
            mutation.error,
            'Не удалось удалить комментарий.',
          )}
          danger
        >
          <div>Комментарий исчезнет из обсуждения тикета.</div>
        </EditDialog>
      ) : (
        editor && (
          <EditDialog
            title={
              editor.kind === CrudAction.Create
                ? 'Добавить комментарий'
                : 'Изменить комментарий'
            }
            confirm={
              editor.kind === CrudAction.Create ? 'Добавить' : 'Сохранить'
            }
            onClose={close}
            onSubmit={() => mutation.mutate()}
            busy={mutation.isPending}
            disabled={!text.trim()}
            error={mutationError(mutation.error)}
          >
            <Textarea
              label="Комментарий"
              autoFocus
              required
              value={text}
              onChange={(event) => setText(event.target.value)}
              maxLength={1000}
            />
          </EditDialog>
        )
      )}
    </>
  );
};
