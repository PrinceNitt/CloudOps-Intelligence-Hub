import { useState } from 'react';
import { useToast } from './ToastProvider';

export function CopyButton({ value, label = 'Copy ID' }: { value: string; label?: string }) {
  const [copied, setCopied] = useState(false);
  const { notify } = useToast();

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(value);
      setCopied(true);
      notify('ID copied to clipboard.', 'info');
      window.setTimeout(() => setCopied(false), 1800);
    } catch {
      notify('Could not copy to clipboard.', 'error');
    }
  };

  return (
    <button
      type="button"
      onClick={() => void handleCopy()}
      className="inline-flex items-center gap-1 rounded-md border border-slate-200 bg-slate-50 px-2 py-1 text-xs font-medium text-slate-600 transition hover:bg-slate-100 hover:text-slate-900"
      title={`Copy ${value}`}
    >
      <span>{copied ? '✓ Copied' : label}</span>
    </button>
  );
}
