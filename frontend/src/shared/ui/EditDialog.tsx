import {
  Alert,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  IconButton,
} from '@mui/material';
import clsx from 'clsx';
import { X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import type { FormEvent, ReactNode } from 'react';
import { Button } from './Button';
import { Input } from './Input';
import styles from './EditDialog.module.css';

interface EditDialogProps {
  title: string;
  confirm: string;
  onClose: () => void;
  onSubmit: (data: FormData) => void;
  busy?: boolean;
  disabled?: boolean;
  error?: string;
  danger?: boolean;
  wide?: boolean;
  contentClassName?: string;
  children: ReactNode;
}

export const EditDialog = ({
  title,
  confirm,
  onClose,
  onSubmit,
  busy,
  disabled,
  error,
  danger,
  wide,
  contentClassName,
  children,
}: EditDialogProps) => {
  const errorRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const alert = errorRef.current;
    if (alert && !busy && document.activeElement === document.body) {
      alert.focus();
    }
  }, [busy, error]);

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!busy && !disabled) onSubmit(new FormData(event.currentTarget));
  };

  return (
    <Dialog
      open
      fullWidth
      maxWidth={wide ? 'md' : 'sm'}
      aria-labelledby="edit-dialog-title"
      onClose={() => {
        if (!busy) onClose();
      }}
    >
      <form onSubmit={submit} className={styles.form}>
        <DialogTitle component="div" className={styles.header}>
          <div id="edit-dialog-title" className={styles.title}>
            {title}
          </div>
          <IconButton
            aria-label="Закрыть"
            title="Закрыть"
            disabled={busy}
            onClick={onClose}
          >
            <X size={19} />
          </IconButton>
        </DialogTitle>
        <DialogContent className={clsx(styles.content, contentClassName)}>
          <fieldset className={styles.fields} disabled={busy}>
            {children}
            {error && (
              <Alert ref={errorRef} severity="error" tabIndex={-1}>
                {error}
              </Alert>
            )}
          </fieldset>
        </DialogContent>
        <DialogActions className={styles.footer}>
          <Button
            variant="outlined"
            color="inherit"
            disabled={busy}
            onClick={onClose}
          >
            Отмена
          </Button>
          <Button
            type="submit"
            color={danger ? 'error' : 'primary'}
            loading={busy}
            disabled={disabled}
          >
            {confirm}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  );
};

export const NameDialog = ({
  label,
  initial = '',
  onSave,
  ...props
}: Omit<EditDialogProps, 'children' | 'onSubmit' | 'disabled'> & {
  label: string;
  initial?: string;
  onSave: (name: string) => void;
}) => {
  const [name, setName] = useState(initial);
  return (
    <EditDialog
      {...props}
      disabled={!name.trim()}
      onSubmit={() => onSave(name.trim())}
    >
      <Input
        label={label}
        autoFocus
        required
        value={name}
        onChange={(event) => setName(event.target.value)}
        maxLength={100}
      />
    </EditDialog>
  );
};
