import {
  Alert,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  IconButton,
} from '@mui/material';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import clsx from 'clsx';
import { Plus, X } from 'lucide-react';
import { useState } from 'react';
import type { FormEvent } from 'react';
import { getStatus } from '../../../../../api/client';
import { createTicket, ticketsQuery } from '../../../../../api/tickets';
import type { CreateTicketDto } from '../../../../../api/tickets';
import {
  attachmentSaveError,
  validateAttachment,
} from '../../../../../shared/helpers/ticketAttachment';
import { Button } from '../../../../../shared/ui/Button';
import { Select } from '../../../../../shared/ui/Select';
import { Textarea } from '../../../../../shared/ui/Textarea';
import { TicketAttachmentPicker } from '../../../../../shared/ui/TicketAttachmentPicker';
import styles from './CreateTicketDialog.module.css';

interface CreateTicketDialogProps {
  projectId: string;
  softwareOptions: { value: string; label: string }[];
  onClose: () => void;
}

export const CreateTicketDialog = ({
  projectId,
  softwareOptions,
  onClose,
}: CreateTicketDialogProps) => {
  const queryClient = useQueryClient();
  const ticketKey = ticketsQuery(projectId).queryKey;
  const [draft, setDraft] = useState<CreateTicketDto>({
    softwareId: '',
    description: '',
    steps: '',
  });
  const [attachment, setAttachment] = useState<File>();
  const attachmentError = validateAttachment(attachment);
  const valid = Boolean(
    draft.softwareId &&
    draft.description.trim() &&
    draft.steps.trim() &&
    !attachmentError,
  );
  const create = useMutation({
    mutationFn: (input: CreateTicketDto) =>
      createTicket(projectId, input, attachment),
    onSuccess: (ticket) => {
      queryClient.setQueryData(ticketKey, (current) => [
        ticket,
        ...(current ?? []).filter(({ id }) => id !== ticket.id),
      ]);
      void queryClient.invalidateQueries({ queryKey: ticketKey });
      onClose();
    },
  });

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!valid || create.isPending) return;
    create.mutate({
      softwareId: draft.softwareId,
      description: draft.description.trim(),
      steps: draft.steps.trim(),
    });
  };

  const status = getStatus(create.error);
  const errorMessage =
    attachmentError ??
    (create.isError
      ? (attachmentSaveError(create.error) ??
        (status === 403
          ? 'У вас нет прав на создание тикета.'
          : status === 400
            ? 'Проверьте выбранное ПО и заполненные поля.'
            : 'Не удалось создать тикет. Попробуйте ещё раз.'))
      : undefined);

  return (
    <Dialog
      open
      fullWidth
      maxWidth="sm"
      aria-labelledby="create-ticket-title"
      onClose={() => {
        if (!create.isPending) onClose();
      }}
    >
      <form onSubmit={submit}>
        <DialogTitle component="div" className={styles.header}>
          <div id="create-ticket-title" className={styles.title}>
            Создать тикет
          </div>
          <IconButton
            aria-label="Закрыть"
            type="button"
            onClick={onClose}
            disabled={create.isPending}
          >
            <X size={19} />
          </IconButton>
        </DialogTitle>
        <DialogContent className={styles.content}>
          <div className={styles.fields}>
            <Select
              id="ticket-software"
              label="ПО проекта"
              options={softwareOptions}
              required
              disabled={create.isPending}
              value={draft.softwareId}
              onChange={(event) =>
                setDraft({ ...draft, softwareId: event.target.value })
              }
            />
            <Textarea
              id="ticket-description"
              label="Описание бага"
              required
              maxLength={1000}
              minRows={3}
              maxRows={6}
              disabled={create.isPending}
              value={draft.description}
              onChange={(event) =>
                setDraft({ ...draft, description: event.target.value })
              }
            />
            <Textarea
              id="ticket-steps"
              label="Шаги воспроизведения"
              required
              maxLength={1000}
              minRows={4}
              maxRows={7}
              disabled={create.isPending}
              value={draft.steps}
              onChange={(event) =>
                setDraft({ ...draft, steps: event.target.value })
              }
            />
            <TicketAttachmentPicker
              name={attachment?.name}
              disabled={create.isPending}
              onChange={(file) => {
                create.reset();
                setAttachment(file ?? undefined);
              }}
            />
            {errorMessage && <Alert severity="error">{errorMessage}</Alert>}
          </div>
        </DialogContent>
        <DialogActions className={styles.actions}>
          <Button
            variant="outlined"
            className={clsx(styles.action, styles.cancel)}
            onClick={onClose}
            disabled={create.isPending}
          >
            Отмена
          </Button>
          <Button
            type="submit"
            className={styles.action}
            startIcon={<Plus size={17} />}
            disabled={!valid}
            loading={create.isPending}
          >
            Создать тикет
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  );
};
