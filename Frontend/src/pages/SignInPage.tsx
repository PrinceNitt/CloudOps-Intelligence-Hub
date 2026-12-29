import { useState } from 'react';
import { useMsal } from '@azure/msal-react';

export function SignInPage({ apiScope }: { apiScope: string }) {
  const { instance } = useMsal();
  const [signingIn, setSigningIn] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSignIn = async () => {
    setError(null);
    setSigningIn(true);
    try {
      await instance.loginRedirect({ scopes: [apiScope] });
    } catch (err) {
      setSigningIn(false);
      setError(err instanceof Error ? err.message : 'Unable to start Microsoft sign-in.');
    }
  };

  return (
    <main className="flex min-h-screen items-center justify-center bg-slate-50 px-4 py-12">
      <div className="w-full max-w-md space-y-6 rounded-xl border border-slate-200 bg-white p-8 shadow-sm">
        <div className="space-y-2 text-center">
          <span className="inline-block rounded-full bg-slate-900 px-3 py-1 text-xs font-semibold tracking-wide text-white">
            CloudOps Intelligence Hub
          </span>
          <h1 className="text-2xl font-semibold text-slate-900">Sign in to your workspace</h1>
          <p className="text-sm text-slate-600">
            Authenticate with Microsoft to connect to your CloudOps API, manage incidents, and run root cause analyses.
          </p>
        </div>

        <ul className="space-y-2 rounded-lg border border-slate-100 bg-slate-50 p-4 text-xs text-slate-700">
          <li>• Track and mitigate live operational incidents</li>
          <li>• Collect telemetry evidence across logs, metrics, and deployments</li>
          <li>• Generate and approve Root Cause Analysis (RCA) reports</li>
          <li>• Verify Azure Functions &amp; SQL cloud connectivity</li>
        </ul>

        {error && (
          <div role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-xs text-red-800">
            {error}
          </div>
        )}

        <button
          type="button"
          disabled={signingIn}
          onClick={() => void handleSignIn()}
          className="w-full rounded-md bg-slate-900 px-4 py-2.5 text-sm font-medium text-white transition hover:bg-slate-700 disabled:opacity-60"
        >
          {signingIn ? 'Redirecting to Microsoft…' : 'Sign in with Microsoft'}
        </button>
      </div>
    </main>
  );
}
