import { createBrowserRouter, Navigate } from 'react-router-dom';
import { AuthorizedLayout } from '../components/AuthorizedLayout/AuthorizedLayout';
import { ProjectLayout } from '../components/ProjectLayout/ProjectLayout';
import { FixPlanPage } from '../pages/authorized/fixPlan/FixPlanPage';
import { MembersPage } from '../pages/authorized/members/MembersPage';
import { ProfilePage } from '../pages/authorized/profile/ProfilePage';
import { ProjectsPage } from '../pages/authorized/projects/ProjectsPage';
import { SoftwarePage } from '../pages/authorized/software/SoftwarePage';
import { TicketDetailsPage } from '../pages/authorized/ticketDetails/TicketDetailsPage';
import { TicketsPage } from '../pages/authorized/tickets/TicketsPage';
import { UsersPage } from '../pages/authorized/users/UsersPage';
import { LoginPage } from '../pages/unauthorized/login/LoginPage';

export const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  {
    element: <AuthorizedLayout />,
    children: [
      { index: true, element: <Navigate to="/projects" replace /> },
      { path: '/projects', element: <ProjectsPage /> },
      { path: '/profile', element: <ProfilePage /> },
      { path: '/users', element: <UsersPage /> },
      {
        path: '/projects/:projectId',
        element: <ProjectLayout />,
        children: [
          { index: true, element: <Navigate to="tickets" replace /> },
          { path: 'tickets', element: <TicketsPage key="tickets" /> },
          { path: 'tickets/:ticketId', element: <TicketDetailsPage /> },
          { path: 'my-tasks', element: <TicketsPage key="mine" mine /> },
          { path: 'fix-plan', element: <FixPlanPage /> },
          { path: 'software', element: <SoftwarePage /> },
          { path: 'members', element: <MembersPage /> },
        ],
      },
    ],
  },
  { path: '*', element: <Navigate to="/projects" replace /> },
]);
