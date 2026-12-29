import { useMsal } from '@azure/msal-react';

export function UserMenu() {
  const { instance, accounts } = useMsal();
  const account = instance.getActiveAccount() ?? accounts[0];

  return (
    <div className="flex items-center gap-3">
      <span className="text-sm text-slate-300">{account?.name ?? account?.username}</span>
      <button
        type="button"
        onClick={() => void instance.logoutRedirect({ account })}
        className="rounded-md px-3 py-1.5 text-sm font-medium text-slate-200 ring-1 ring-slate-600 hover:bg-slate-700"
      >
        Sign out
      </button>
    </div>
  );
}
