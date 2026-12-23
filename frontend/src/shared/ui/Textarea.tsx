import { Input } from './Input';
import type { InputProps } from './Input';

export function Textarea(props: InputProps) {
  return <Input minRows={3} {...props} multiline />;
}
