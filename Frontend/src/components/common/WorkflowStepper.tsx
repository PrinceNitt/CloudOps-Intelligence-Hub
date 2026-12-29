export function WorkflowStepper({
  steps,
  currentStep,
}: {
  steps: readonly string[];
  currentStep: string;
}) {
  const currentIndex = Math.max(0, steps.indexOf(currentStep));

  return (
    <ol aria-label="Lifecycle progress" className="flex flex-wrap items-center gap-2">
      {steps.map((step, index) => {
        const isDone = index < currentIndex;
        const isCurrent = index === currentIndex;
        return (
          <li key={step} className="flex items-center gap-2">
            <span
              className={`inline-flex items-center gap-1.5 rounded-full px-3 py-1 text-xs font-medium ring-1 ring-inset transition ${
                isCurrent
                  ? 'bg-slate-900 text-white ring-slate-900'
                  : isDone
                    ? 'bg-emerald-50 text-emerald-800 ring-emerald-200'
                    : 'bg-slate-50 text-slate-500 ring-slate-200'
              }`}
            >
              <span aria-hidden="true">{isDone ? '✓' : index + 1}</span>
              <span>{step}</span>
            </span>
            {index < steps.length - 1 && (
              <span aria-hidden="true" className="text-xs text-slate-300">
                →
              </span>
            )}
          </li>
        );
      })}
    </ol>
  );
}
