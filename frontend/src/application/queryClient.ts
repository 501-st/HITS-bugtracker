import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query';
import { isAxiosError } from 'axios';
import { sessionKey } from '../api/auth';
import type { CurrentUserResponseDto } from '../api/auth';
import { getStatus } from '../api/client';

function handleUnauthorized(error: unknown) {
  if (
    isAxiosError(error) &&
    getStatus(error) === 401 &&
    error.config?.url !== '/auth/login'
  ) {
    queryClient.setQueryData(sessionKey, null);
  }
}

export const queryClient = new QueryClient({
  queryCache: new QueryCache({ onError: handleUnauthorized }),
  mutationCache: new MutationCache({ onError: handleUnauthorized }),
  defaultOptions: {
    queries: {
      retry: (failureCount, error) => {
        const status = getStatus(error);
        return failureCount === 0 && (!status || status >= 500);
      },
    },
  },
});

export function updateSession(user: CurrentUserResponseDto | null) {
  queryClient.removeQueries({
    predicate: ({ queryKey }) => queryKey[0] !== sessionKey[0],
  });
  queryClient.setQueryData(sessionKey, user);
}
