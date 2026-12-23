import { MenuItem } from '@mui/material';
import type { TextFieldProps } from '@mui/material';
import { Input } from './Input';

type SelectProps = TextFieldProps & {
  options: { value: string; label: string }[];
  showEmptyValue?: boolean;
};

export function Select({
  options,
  showEmptyValue,
  slotProps,
  ...props
}: SelectProps) {
  return (
    <Input
      {...props}
      select
      slotProps={
        showEmptyValue
          ? {
              ...slotProps,
              inputLabel: (ownerState) => ({
                ...(typeof slotProps?.inputLabel === 'function'
                  ? slotProps.inputLabel(ownerState)
                  : slotProps?.inputLabel),
                shrink: true,
              }),
              select: (ownerState) => ({
                ...(typeof slotProps?.select === 'function'
                  ? slotProps.select(ownerState)
                  : slotProps?.select),
                displayEmpty: true,
              }),
            }
          : slotProps
      }
    >
      {options.map(({ value, label }) => (
        <MenuItem value={value} key={value}>
          {label}
        </MenuItem>
      ))}
    </Input>
  );
}
