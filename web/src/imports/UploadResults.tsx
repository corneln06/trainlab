import type { ImportFileOutcome, ImportFileResult } from './importTypes';

const badgeClass: Record<ImportFileOutcome, string> = {
  Queued: 'badge-info',
  Duplicate: 'badge-warning',
  Rejected: 'badge-error',
};

export function UploadResults({ results }: { results: ImportFileResult[] }) {
  return (
    <ul className="divide-y divide-base-300 rounded-box border border-base-300">
      {results.map((result, index) => (
        <li key={`${result.fileName}-${index}`} className="flex items-center justify-between gap-4 p-3">
          <div className="min-w-0">
            <p className="truncate font-medium">{result.fileName}</p>
            {result.reason && <p className="text-sm text-error">{result.reason}</p>}
            {result.outcome === 'Duplicate' && (
              <p className="text-sm opacity-70">Already imported.</p>
            )}
          </div>
          <span className={`badge ${badgeClass[result.outcome]}`}>{result.outcome}</span>
        </li>
      ))}
    </ul>
  );
}