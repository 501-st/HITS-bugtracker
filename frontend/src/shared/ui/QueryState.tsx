import { Alert, CircularProgress } from '@mui/material';
import { RotateCw } from 'lucide-react';
import { Button } from './Button';
import styles from './ui.module.css';

export function Loader() {
  return (
    <div className={styles.state} role="status">
      <CircularProgress size={26} aria-hidden="true" />
      <div>Загрузка…</div>
    </div>
  );
}

export function QueryError({
  message,
  onRetry,
}: {
  message: string;
  onRetry?: () => void;
}) {
  return (
    <div className={styles.state}>
      <Alert severity="error">{message}</Alert>
      {onRetry && (
        <Button
          variant="outlined"
          startIcon={<RotateCw size={16} />}
          onClick={onRetry}
        >
          Повторить
        </Button>
      )}
    </div>
  );
}
