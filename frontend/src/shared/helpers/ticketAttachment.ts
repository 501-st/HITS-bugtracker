import { HttpStatusCode, isAxiosError } from 'axios';
import { getStatus } from '../../api/client';

const attachmentSizeError = 'Файл не должен быть больше 5 МБ.';

export const validateAttachment = (file: File | null | undefined) => {
  if (!file) return undefined;
  if (file.size > 5 * 1024 * 1024) return attachmentSizeError;
  if (!file.size || !/\.(png|svg|jpe?g)$/i.test(file.name)) {
    return 'Выберите непустой файл PNG, SVG, JPG или JPEG.';
  }
};

export const attachmentSaveError = (error: unknown) => {
  if (getStatus(error) === HttpStatusCode.PayloadTooLarge) {
    return attachmentSizeError;
  }
  if (
    isAxiosError<{ code?: string }>(error) &&
    error.response?.data.code === 'InvalidAttachment'
  ) {
    return 'Содержимое файла не соответствует формату.';
  }
};
