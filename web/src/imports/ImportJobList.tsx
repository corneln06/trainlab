import type { ImportJob, ImportStatus } from './importTypes';

const badgeClass: Record<ImportStatus, string> = {
  Queued: 'badge-ghost',
  Processing: 'badge-info',
  Completed: 'badge-success',
  Failed: 'badge-error',
};

function StatusBadge({ status }: { status: ImportStatus }) {
  const busy = status === 'Queued' || status === 'Processing';
  return (
    <span className={`badge gap-1 ${badgeClass[status]}`}>
      {busy && <span className="loading loading-spinner loading-xs" />}
      {status}
    </span>
  );
}

export function ImportJobList({ jobs }: { jobs: ImportJob[] }) {
  if (jobs.length === 0) {
    return <p className="opacity-70">No imports yet.</p>;
  }

  return (
    <div className="overflow-x-auto">
      <table className="table">
        <thead>
          <tr>
            <th>File</th>
            <th>Status</th>
            <th>Uploaded</th>
          </tr>
        </thead>
        <tbody>
          {jobs.map((job) => (
            <tr key={job.id}>
              <td>
                <p className="font-medium">{job.fileName}</p>
                {job.error && <p className="text-sm text-error">{job.error}</p>}
              </td>
              <td>
                <StatusBadge status={job.status} />
              </td>
              <td className="whitespace-nowrap">{new Date(job.createdAt).toLocaleString()}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}