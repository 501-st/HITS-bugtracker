import { Alert, IconButton, InputAdornment } from '@mui/material';
import { useMutation, useQuery } from '@tanstack/react-query';
import { Eye, EyeOff, LogIn } from 'lucide-react';
import { useState } from 'react';
import type { FormEvent } from 'react';
import { Navigate } from 'react-router-dom';
import { login, sessionQuery } from '../../../api/auth';
import { getStatus } from '../../../api/client';
import { updateSession } from '../../../application/queryClient';
import { Brand } from '../../../shared/ui/Brand';
import { Button } from '../../../shared/ui/Button';
import { Input } from '../../../shared/ui/Input';
import { Loader } from '../../../shared/ui/QueryState';
import styles from './LoginPage.module.css';

export function LoginPage() {
  const session = useQuery(sessionQuery);
  const [userName, setUserName] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const signIn = useMutation({
    mutationFn: login,
    onSuccess: updateSession,
    gcTime: 0,
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!userName.trim() || !password || signIn.isPending) return;
    signIn.mutate({ userName: userName.trim(), password });
  }

  if (session.data) return <Navigate to="/projects" replace />;

  const invalidCredentials = getStatus(signIn.error) === 401;

  return (
    <div className={styles.page}>
      <div className={styles.container}>
        <Brand />
        {session.isPending ? (
          <div className={styles.panel}>
            <Loader />
          </div>
        ) : (
          <form
            className={styles.panel}
            onSubmit={submit}
            aria-labelledby="login-title"
          >
            <div
              className={styles.title}
              id="login-title"
              role="heading"
              aria-level={1}
            >
              Вход в систему
            </div>
            <div className={styles.fields}>
              <Input
                id="login-username"
                name="username"
                label="Логин"
                autoComplete="username"
                required
                maxLength={256}
                error={invalidCredentials}
                disabled={signIn.isPending}
                value={userName}
                onChange={(event) => setUserName(event.target.value)}
              />
              <Input
                id="login-password"
                name="password"
                label="Пароль"
                autoComplete="current-password"
                type={showPassword ? 'text' : 'password'}
                required
                error={invalidCredentials}
                disabled={signIn.isPending}
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                slotProps={{
                  input: {
                    endAdornment: (
                      <InputAdornment position="end">
                        <IconButton
                          type="button"
                          edge="end"
                          aria-label={
                            showPassword ? 'Скрыть пароль' : 'Показать пароль'
                          }
                          onClick={() => setShowPassword(!showPassword)}
                        >
                          {showPassword ? (
                            <EyeOff size={18} />
                          ) : (
                            <Eye size={18} />
                          )}
                        </IconButton>
                      </InputAdornment>
                    ),
                  },
                }}
              />
            </div>
            {signIn.isError && (
              <Alert severity="error">
                {invalidCredentials
                  ? 'Неверный логин или пароль.'
                  : 'Не удалось войти. Попробуйте ещё раз.'}
              </Alert>
            )}
            <Button
              type="submit"
              fullWidth
              loading={signIn.isPending}
              startIcon={<LogIn size={17} />}
            >
              Войти
            </Button>
          </form>
        )}
      </div>
    </div>
  );
}
