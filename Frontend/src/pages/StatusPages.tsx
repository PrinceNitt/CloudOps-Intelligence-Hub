import { Link } from 'react-router';

export function NotFoundPage() {
  return (
    <section className="space-y-3 py-10 text-center">
      <h1 className="text-xl font-semibold">Page not found</h1>
      <Link to="/incidents" className="text-sm text-slate-600 hover:underline">
        Go to incidents
      </Link>
    </section>
  );
}

export function ConfigErrorPage({ errors }: { errors: string[] }) {
  return (
    <main className="mx-auto max-w-xl p-8">
      <div role="alert" className="rounded-md border border-red-200 bg-red-50 p-6 text-sm text-red-800">
        <h1 className="text-base font-semibold">CloudOps frontend is not configured</h1>
        <p className="mt-2">Fix these build-time environment variables and rebuild:</p>
        <ul className="mt-2 list-disc pl-5">
          {errors.map((error) => (
            <li key={error}>{error}</li>
          ))}
        </ul>
      </div>
    </main>
  );
}
