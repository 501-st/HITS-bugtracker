import { InputAdornment, TextField } from '@mui/material';
import type { TextFieldProps } from '@mui/material';
import clsx from 'clsx';
import { Search } from 'lucide-react';
import { useState } from 'react';
import styles from './ui.module.css';

export type InputProps = TextFieldProps & { maxLength?: number };

export const Input = ({
  className,
  maxLength,
  value,
  defaultValue,
  onChange,
  helperText,
  slotProps,
  ...props
}: InputProps) => {
  const [length, setLength] = useState(() => String(defaultValue ?? '').length);

  return (
    <TextField
      fullWidth
      size="small"
      className={clsx(styles.field, className)}
      {...props}
      value={value}
      defaultValue={defaultValue}
      onChange={(event) => {
        if (maxLength !== undefined && value === undefined) {
          setLength(event.target.value.length);
        }
        onChange?.(event);
      }}
      slotProps={
        maxLength === undefined
          ? slotProps
          : {
              ...slotProps,
              htmlInput: (ownerState) => ({
                ...(typeof slotProps?.htmlInput === 'function'
                  ? slotProps.htmlInput(ownerState)
                  : slotProps?.htmlInput),
                maxLength,
              }),
            }
      }
      helperText={
        maxLength === undefined ? (
          helperText
        ) : (
          <>
            {helperText}
            <span className={styles.characterCount}>
              {value === undefined ? length : String(value ?? '').length}/
              {maxLength}
            </span>
          </>
        )
      }
    />
  );
};

export const SearchInput = (props: InputProps) => (
  <Input
    {...props}
    slotProps={{
      ...props.slotProps,
      input: {
        startAdornment: (
          <InputAdornment position="start">
            <Search size={17} aria-hidden="true" />
          </InputAdornment>
        ),
      },
    }}
  />
);
