import { useOutletContext } from 'react-router-dom';
import type { CurrentUserResponseDto } from '../../api/auth';
import type { ProjectResponseDto } from '../../api/projects';

export interface ProjectWorkspace {
  project: ProjectResponseDto;
  user: CurrentUserResponseDto;
  admin: boolean;
}

export const useProjectWorkspace = () => useOutletContext<ProjectWorkspace>();
