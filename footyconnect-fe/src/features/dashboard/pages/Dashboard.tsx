import { useNavigate } from 'react-router-dom';
import { Button } from '@/shared/ui/button';
import { useAuth } from '@/features/auth/context/AuthContext';

const Dashboard = () => {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  const handleSignOut = () => {
    logout();
    navigate('/login');
  };

  return (
    <div className="flex min-h-svh flex-col items-center justify-center gap-4">
      <h1 className="text-2xl font-semibold">Dashboard</h1>
      {user && <p className="text-muted-foreground">Signed in as {user.email}</p>}
      <Button onClick={handleSignOut}>Sign out</Button>
    </div>
  );
};

export default Dashboard;