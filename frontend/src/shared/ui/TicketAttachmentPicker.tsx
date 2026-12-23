import { IconButton } from '@mui/material';
import { Paperclip, X } from 'lucide-react';
import { useRef } from 'react';
import { Button } from './Button';
import styles from './TicketAttachment.module.css';

interface TicketAttachmentPickerProps {
  name?: string | null;
  willRemove?: boolean;
  disabled?: boolean;
  onChange: (file: File | null) => void;
}

export const TicketAttachmentPicker = ({
  name,
  willRemove,
  disabled,
  onChange,
}: TicketAttachmentPickerProps) => {
  const input = useRef<HTMLInputElement>(null);
  const focusNextAction = useRef(false);
  const focusAction = (button: HTMLButtonElement | null) => {
    if (button && focusNextAction.current) {
      focusNextAction.current = false;
      button.focus();
    }
  };
  const change = (file: File | null) => {
    focusNextAction.current = true;
    onChange(file);
  };

  return (
    <div className={styles.editor}>
      <div className={styles.row}>
        <input
          ref={input}
          type="file"
          accept=".png,.svg,.jpg,.jpeg"
          hidden
          disabled={disabled}
          onChange={(event) => {
            const file = event.target.files?.[0];
            if (file) change(file);
            event.target.value = '';
          }}
        />
        {name ? (
          <>
            <span className={styles.name}>{name}</span>
            <IconButton
              ref={focusAction}
              type="button"
              aria-label="Удалить вложение"
              title="Удалить вложение"
              size="small"
              disabled={disabled}
              onClick={() => change(null)}
            >
              <X size={17} />
            </IconButton>
          </>
        ) : (
          <Button
            ref={focusAction}
            variant="outlined"
            startIcon={<Paperclip size={16} />}
            disabled={disabled}
            onClick={() => input.current?.click()}
          >
            Добавить файл
          </Button>
        )}
        {willRemove && <span className={styles.name}>Файл будет удалён</span>}
      </div>
      <div className={styles.hint}>PNG, SVG, JPG, JPEG · до 5 МБ</div>
    </div>
  );
};
