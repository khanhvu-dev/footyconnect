import { createBrowserRouter, Navigate } from 'react-router-dom';
import Dashboard from '@/features/dashboard/pages/Dashboard';
import RequireAuth from '@/features/auth/routes/RequireAuth';
import Login from '@/features/auth/pages/Login';
import Register from '@/features/auth/pages/Register';
import Placeholder from '@/shared/pages/Placeholder';

export const router = createBrowserRouter([
  {
    path: '/login',
    element: <Login />,
  },
  {
    path: '/register',
    element: <Register />,
  },
  {
    element: <RequireAuth />,
    children: [
      { path: '/', element: <Dashboard /> },
      { path: '/dashboard', element: <Dashboard /> },
      { path: '/teams', element: <Placeholder title="Teams" /> },
      { path: '/teams/:id', element: <Placeholder title="Team" /> },
      { path: '/discover', element: <Placeholder title="Discover" /> },
      { path: '/matches', element: <Placeholder title="Matches" /> },
      { path: '/pitches', element: <Placeholder title="Pitches" /> },
      { path: '/profile', element: <Placeholder title="Profile" /> },
    ],
  },
  {
    path: '*',
    element: <Navigate to="/" replace />,
  },
]);
