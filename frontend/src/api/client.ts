import axios from 'axios';

export const api = axios.create({ baseURL: '/api', withCredentials: true });

export function getStatus(error: unknown) {
  return axios.isAxiosError(error) ? error.response?.status : undefined;
}
