import { useState, type FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { LogIn } from 'lucide-react';
import { Button } from '@/shared/ui/button';
import { Card, CardContent } from '@/shared/ui/card';
import { Input } from '@/shared/ui/input';
import { Label } from '@/shared/ui/label';
import { useAuth } from '@/features/auth/context/AuthContext';
import { useLogin } from '@/features/auth/hooks/useLogin';
import { ApiError } from '@/shared/api/errors';

type LocationState = {
  from?: { pathname?: string };
};

const LoginComponent = () => {
  const navigate = useNavigate();
  const location = useLocation();
  const { login } = useAuth();
  const loginMutation = useLogin();
  const [error, setError] = useState<string | null>(null);

  const from = (location.state as LocationState | null)?.from?.pathname ?? '/dashboard';

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError(null);

    const formData = new FormData(event.currentTarget);
    const email = String(formData.get('email') ?? '').trim();
    const password = String(formData.get('password') ?? '');

    if (!email || !password) {
      setError('Email and password are required.');
      return;
    }

    try {
      const result = await loginMutation.mutateAsync({ email, password });
      login(result);
      navigate(from, { replace: true });
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.message);
      } else {
        setError('Something went wrong. Please try again.');
      }
    }
  };

  return (
    <main className="relative flex min-h-svh flex-col items-center justify-center gap-7 bg-[#f4f7f4] px-6 py-12 text-[#17251d]">
      <div
        aria-hidden="true"
        className="pointer-events-none absolute inset-0 bg-[radial-gradient(120%_80%_at_50%_-10%,rgba(22,131,74,.13),transparent_60%),linear-gradient(to_bottom,rgba(232,245,236,.65),rgba(244,247,244,0)_45%)]"
      />
      <div className="relative flex items-center gap-3 text-[22px] font-extrabold tracking-[-0.04em]">
        <span className="grid h-[42px] w-[42px] place-items-center rounded-[13px] bg-[#16834a] text-white shadow-[0_8px_18px_rgba(22,131,74,.28)]">
          <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M12 22 5 20l1.5-4.5L9 12l2.5-3.5L15 11l1 5Z" />
            <path d="M6 16l-3 2" />
            <path d="M18 8 22.5 5.5" />
            <path d="m14 6 1.5-4" />
            <circle cx="18" cy="2" r="1" />
          </svg>
        </span>
        FootyConnect
      </div>

      <Card className="relative w-full max-w-[420px] rounded-[18px] border-[#e7ede8] py-0 shadow-[0_24px_70px_rgba(21,48,31,.13),0_2px_8px_rgba(21,48,31,.04)]">
        <CardContent className="px-8 py-8">
          <h1 className="text-[26px] font-extrabold leading-tight tracking-[-0.03em]">Welcome back</h1>
          <p className="mt-2 mb-6 text-[13.5px] text-[#718078]">Sign in to organize your next match</p>

          <form className="grid gap-4" onSubmit={handleSubmit} noValidate>
            <div className="grid gap-1.5">
              <Label htmlFor="email" className="text-xs font-bold text-[#33443a]">Email</Label>
              <Input
                id="email"
                name="email"
                type="email"
                autoComplete="email"
                placeholder="you@example.com"
                required
                className="h-[43px] rounded-[9px] border-[#e7ede8] bg-white px-3 text-sm shadow-none placeholder:text-[#9aa79f] focus-visible:border-[#16834a] focus-visible:ring-[3px] focus-visible:ring-[#16834a]/12"
              />
            </div>

            <div className="grid gap-1.5">
              <Label htmlFor="password" className="text-xs font-bold text-[#33443a]">Password</Label>
              <Input
                id="password"
                name="password"
                type="password"
                autoComplete="current-password"
                placeholder="••••••••"
                required
                className="h-[43px] rounded-[9px] border-[#e7ede8] bg-white px-3 text-sm shadow-none placeholder:text-[#9aa79f] focus-visible:border-[#16834a] focus-visible:ring-[3px] focus-visible:ring-[#16834a]/12"
              />
            </div>

            {error && (
              <div role="alert" className="rounded-[9px] border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
                {error}
              </div>
            )}

            <Button
              type="submit"
              disabled={loginMutation.isPending}
              className="mt-1 h-[45px] w-full rounded-[9px] bg-[#16834a] text-sm font-bold text-white shadow-[0_8px_18px_rgba(22,131,74,.22)] hover:bg-[#116d3d]"
            >
              <LogIn className="size-4" aria-hidden="true" />
              {loginMutation.isPending ? 'Signing in...' : 'Sign in'}
            </Button>
          </form>

          <p className="mt-5 text-center text-[13px] text-[#718078]">
            Don&apos;t have an account?{' '}
            <Link to="/register" className="font-bold text-[#17251d] hover:underline">
              Create one
            </Link>
          </p>

          <div className="mt-5 rounded-[9px] border border-[#16834a]/20 bg-[#e8f5ec] px-3 py-2.5 text-[11.5px] leading-relaxed text-[#1d5c37]">
            <strong className="font-extrabold">Demo:</strong> sign in using the seeded admin credentials configured for the backend.
          </div>
        </CardContent>
      </Card>

      <p className="relative text-[11px] tracking-[0.02em] text-[#8a988f]">FootyConnect · Find your next match</p>
    </main>
  );
};

export default LoginComponent;
