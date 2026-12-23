import { Alert, InputAdornment } from '@mui/material';
import { useMutation, useQuery } from '@tanstack/react-query';
import clsx from 'clsx';
import {
  Link,
  Navigate,
  NavLink,
  Outlet,
  useMatch,
  useNavigate,
} from 'react-router-dom';
import { logout, sessionQuery, SystemRole } from '../../api/auth';
import { membersQuery } from '../../api/members';
import { projectsQuery } from '../../api/projects';
import { updateSession } from '../../application/queryClient';
import { roleLabels } from '../../shared/helpers/projectRoles';
import { Brand } from '../../shared/ui/Brand';
import { Button } from '../../shared/ui/Button';
import { Loader, QueryError } from '../../shared/ui/QueryState';
import { Select } from '../../shared/ui/Select';
import { WorkspaceIcon } from '../../shared/ui/WorkspaceIcon';
import styles from './AuthorizedLayout.module.css';

const projectLinks = [
  { key: 'tickets', label: 'Тикеты', icon: 'reports' },
  { key: 'my-tasks', label: 'Мои задачи', icon: 'tasks' },
  { key: 'fix-plan', label: 'План исправлений', icon: 'roadmap' },
  { key: 'software', label: 'ПО проекта', icon: 'terminal' },
  { key: 'members', label: 'Участники', icon: 'team' },
] as const;

export const AuthorizedLayout = () => {
  const session = useQuery(sessionQuery);
  const projectId = useMatch('/projects/:projectId/*')?.params.projectId;
  const projects = useQuery({
    ...projectsQuery,
    enabled: Boolean(session.data && projectId),
  });
  const active = projects.data?.find(({ id }) => id === projectId);
  const members = useQuery({
    ...membersQuery(active?.id ?? ''),
    enabled: Boolean(active),
  });
  const navigate = useNavigate();
  const signOut = useMutation({
    mutationFn: logout,
    onSuccess: () => updateSession(null),
  });

  if (session.isPending)
    return (
      <div className={styles.session}>
        <Loader />
      </div>
    );
  if (session.isError) {
    return (
      <div className={styles.session}>
        <QueryError
          message="Не удалось проверить вход."
          onRetry={() => void session.refetch()}
        />
      </div>
    );
  }
  if (!session.data) return <Navigate to="/login" replace />;

  const user = session.data;
  const role =
    active && members.data?.find(({ userId }) => userId === user.id)?.role;
  const admin = user.roles.includes(SystemRole.Admin);
  const roleLabel = role
    ? roleLabels[role]
    : admin && !projectId
      ? 'Администратор'
      : undefined;
  const navClass = ({ isActive }: { isActive: boolean }) =>
    clsx(styles.navLink, isActive && styles.active);
  const initials = user.fullName
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((part) => part[0])
    .join('')
    .toUpperCase();

  return (
    <div className={styles.layout}>
      <header className={styles.header}>
        <div className={styles.topbar}>
          <NavLink
            to="/projects"
            aria-label="BugTracker: проекты"
            className={styles.logo}
          >
            <Brand />
          </NavLink>
          <nav className={styles.globalNav} aria-label="Рабочая область">
            <NavLink end to="/projects" className={navClass}>
              <WorkspaceIcon name="folder" />
              {admin ? 'Все проекты' : 'Проекты'}
            </NavLink>
            {admin && (
              <NavLink to="/users" className={navClass}>
                <WorkspaceIcon name="directory" />
                Пользователи
              </NavLink>
            )}
          </nav>
          <div className={clsx(styles.account, roleLabel && styles.withRole)}>
            <div className={styles.profile}>
              {roleLabel ? (
                <WorkspaceIcon name="shield" />
              ) : (
                <span className={styles.avatar} aria-hidden="true">
                  {initials}
                </span>
              )}
              <Link
                to="/profile"
                className={styles.name}
                aria-label={`${user.fullName} — мой профиль`}
                title={user.fullName}
              >
                {user.fullName}
              </Link>
              {roleLabel && (
                <span className={styles.accountRole}>{roleLabel}</span>
              )}
            </div>
            <Button
              variant={roleLabel ? 'text' : 'outlined'}
              title="Выйти"
              aria-label="Выйти"
              className={styles.signOut}
              startIcon={<WorkspaceIcon name="sign-out" size={18} />}
              loading={signOut.isPending}
              onClick={() => signOut.mutate()}
            >
              Выйти
            </Button>
          </div>
        </div>
        {active && (
          <div className={styles.projectBar}>
            <div className={styles.projectNavigation}>
              <div className={styles.projectSwitch}>
                <Select
                  id="active-project"
                  value={active.id}
                  options={(projects.data ?? []).map(({ id, name }) => ({
                    value: id,
                    label: name,
                  }))}
                  slotProps={{
                    input: {
                      startAdornment: (
                        <InputAdornment position="start">
                          <WorkspaceIcon name="folder" />
                        </InputAdornment>
                      ),
                    },
                    select: {
                      inputProps: { 'aria-label': 'Активный проект' },
                    },
                  }}
                  onChange={(event) =>
                    void navigate(`/projects/${event.target.value}/tickets`)
                  }
                />
              </div>
              <nav className={styles.projectTabs} aria-label="Разделы проекта">
                {projectLinks.map(({ key, label, icon }) => (
                  <NavLink
                    key={key}
                    to={`/projects/${active.id}/${key}`}
                    className={navClass}
                  >
                    <WorkspaceIcon name={icon} />
                    {label}
                  </NavLink>
                ))}
              </nav>
            </div>
          </div>
        )}
      </header>
      <main className={styles.content}>
        {signOut.isError && (
          <Alert severity="error">Не удалось выйти. Попробуйте ещё раз.</Alert>
        )}
        <Outlet context={user} />
      </main>
    </div>
  );
};
