import { ProjectRole } from '../../api/members';

export const roleLabels: Record<ProjectRole, string> = {
  [ProjectRole.Tester]: 'Тестировщик',
  [ProjectRole.Developer]: 'Разработчик',
  [ProjectRole.TeamLead]: 'Тимлид',
};

export const roleOptions = Object.entries(roleLabels).map(([value, label]) => ({
  value,
  label,
}));
