import { HttpStatusCode, isAxiosError } from 'axios';
import { getStatus } from '../../api/client';

export enum CrudAction {
  Create = 'create',
  Edit = 'edit',
  Delete = 'delete',
}

export const fieldValue = (data: FormData, key: string) =>
  String(data.get(key) ?? '').trim();

export const mutationError = (
  error: unknown,
  fallback = 'Не удалось сохранить изменения.',
) => {
  if (!error) return undefined;
  switch (getStatus(error)) {
    case 400:
      return 'Проверьте заполненные поля.';
    case 403:
      return 'У вас нет прав на это действие.';
    case 404:
      return 'Запись не найдена. Обновите страницу.';
    case 409:
      return 'Такая запись уже существует или конфликтует с текущими данными.';
    default:
      return fallback;
  }
};

enum UserValidationCode {
  DuplicateUserName = 'DuplicateUserName',
  DuplicateEmail = 'DuplicateEmail',
  InvalidUserName = 'InvalidUserName',
  InvalidEmail = 'InvalidEmail',
  PasswordRequiresDigit = 'PasswordRequiresDigit',
  PasswordRequiresLower = 'PasswordRequiresLower',
  PasswordRequiresUpper = 'PasswordRequiresUpper',
  PasswordRequiresNonAlphanumeric = 'PasswordRequiresNonAlphanumeric',
}

const validationMessages: Record<UserValidationCode, string> = {
  [UserValidationCode.DuplicateUserName]: 'Этот логин уже занят.',
  [UserValidationCode.DuplicateEmail]: 'Эта почта уже используется.',
  [UserValidationCode.InvalidUserName]: 'Логин содержит недопустимые символы.',
  [UserValidationCode.InvalidEmail]: 'Укажите корректный адрес почты.',
  [UserValidationCode.PasswordRequiresDigit]: 'Добавьте в пароль цифру.',
  [UserValidationCode.PasswordRequiresLower]:
    'Добавьте в пароль строчную латинскую букву.',
  [UserValidationCode.PasswordRequiresUpper]:
    'Добавьте в пароль заглавную латинскую букву.',
  [UserValidationCode.PasswordRequiresNonAlphanumeric]:
    'Добавьте в пароль спецсимвол.',
};

interface UserValidationResponse {
  errors?:
    | { code: UserValidationCode; description: string }[]
    | Record<string, string[]>;
}

export const userMutationError = (error: unknown) => {
  if (
    !isAxiosError<UserValidationResponse>(error) ||
    error.response?.status !== HttpStatusCode.BadRequest
  ) {
    return mutationError(error);
  }

  const errors = error.response.data?.errors;
  const messages = Array.isArray(errors)
    ? errors.map(
        ({ code, description }) => validationMessages[code] ?? description,
      )
    : Object.values(errors ?? {}).flat();

  return messages.filter(Boolean).join(' ') || mutationError(error);
};
