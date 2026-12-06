import { useState } from 'react';
import { DropZone } from '../imports/DropZone';
import { ImportJobList } from '../imports/ImportJobList';
import { UploadResults } from '../imports/UploadResults';
import { validateFiles } from '../imports/importRules';
import { useImportJobs, useUploadFiles } from '../imports/useImports';

export default function ImportPage() {
  const upload = useUploadFiles();
  const jobs = useImportJobs();
  const [clientErrors, setClientErrors] = useState<string[]>([]);

  function handleFiles(files: File[]) {
    const errors = validateFiles(files);
    setClientErrors(errors);
    if (errors.length === 0) {
      upload.mutate(files);
    }
  }

  return (
    <div className="mx-auto flex max-w-4xl flex-col gap-6">
      <h1 className="text-2xl font-bold">Import activities</h1>

      <DropZone onFiles={handleFiles} disabled={upload.isPending} />

      {upload.isPending && (
        <div className="flex items-center gap-2">
          <span className="loading loading-spinner loading-sm" /> Uploading…
        </div>
      )}

      {clientErrors.length > 0 && (
        <div role="alert" className="alert alert-warning">
          <ul>
            {clientErrors.map((error) => (
              <li key={error}>{error}</li>
            ))}
          </ul>
        </div>
      )}

      {upload.isError && (
        <div role="alert" className="alert alert-error">
          {upload.error.message}
        </div>
      )}

      {upload.data && (
        <section className="flex flex-col gap-2">
          <h2 className="text-lg font-semibold">Last upload</h2>
          <UploadResults results={upload.data.files} />
        </section>
      )}

      <section className="flex flex-col gap-2">
        <h2 className="text-lg font-semibold">Recent imports</h2>
        {jobs.isPending && <span className="loading loading-spinner" />}
        {jobs.isError && <div className="alert alert-error">{jobs.error.message}</div>}
        {jobs.data && <ImportJobList jobs={jobs.data} />}
      </section>
    </div>
  );
}