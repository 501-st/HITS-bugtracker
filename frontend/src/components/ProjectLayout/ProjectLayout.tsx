import { useQuery } from '@tanstack/react-query';
import { HttpStatusCode } from 'axios';
import { Link, Outlet, useOutletContext, useParams } from 'react-router-dom';
import { SystemRole } from '../../api/auth';
import type { CurrentUserResponseDto } from '../../api/auth';
import { getStatus } from '../../api/client';
import { membersQuery } from '../../api/members';
import { projectsQuery } from '../../api/projects';
import { Loader, QueryError } from '../../shared/ui/QueryState';
import type { ProjectWorkspace } from './useProjectWorkspace';

export const ProjectLayout = () => {
  const { projectId } = useParams();
  const user = useOutletContext<CurrentUserResponseDto>();
  const projects = useQuery(projectsQuery);
  const project = projects.data?.find(({ id }) => id === projectId);
  const access = useQuery({
    ...membersQuery(projectId ?? ''),
    enabled: Boolean(project),
  });
  const accessStatus = getStatus(access.error);

  if (projects.isPending) return <Loader />;
  if (projects.isError && !projects.data)
    return (
      <QueryError
        message="Не удалось загрузить проекты."
        onRetry={() => void projects.refetch()}
      />
    );
  if (
    !project ||
    accessStatus === HttpStatusCode.Forbidden ||
    accessStatus === HttpStatusCode.NotFound
  )
    return (
      <div>
        <Link to="/projects">К проектам</Link>
        <QueryError message="Проект не найден или у вас нет к нему доступа." />
      </div>
    );

  return (
    <Outlet
      key={project.id}
      context={
        {
          project,
          user,
          admin: user.roles.includes(SystemRole.Admin),
        } satisfies ProjectWorkspace
      }
    />
  );
};
