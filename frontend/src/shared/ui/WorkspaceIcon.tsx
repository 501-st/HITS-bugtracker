type WorkspaceIconName =
  | 'folder'
  | 'directory'
  | 'shield'
  | 'sign-out'
  | 'reports'
  | 'tasks'
  | 'roadmap'
  | 'terminal'
  | 'team'
  | 'filter';

export const WorkspaceIcon = ({
  name,
  size = 20,
}: {
  name: WorkspaceIconName;
  size?: number;
}) => (
  <svg width={size} height={size} aria-hidden="true" focusable="false">
    <use href={`/workspace-icons.svg#${name}`} />
  </svg>
);
