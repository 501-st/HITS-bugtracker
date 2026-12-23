import { Button as MuiButton } from '@mui/material';
import type { ButtonProps } from '@mui/material';
import clsx from 'clsx';
import styles from './ui.module.css';

export function Button({ className, ...props }: ButtonProps) {
  return (
    <MuiButton
      type="button"
      variant="contained"
      className={clsx(styles.button, className)}
      {...props}
    />
  );
}
