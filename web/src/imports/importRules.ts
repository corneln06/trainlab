import type { ImportJob } from './importTypes';


export const MAX_FILES = 20;
export const MAX_FILE_BYTES = 20 * 1024 * 1024;

type FileLike = Pick<File, 'name' | 'size'>;

export function validateFiles(files: readonly FileLike[]): string[] {
  const errors: string[] = [];

  if (files.length === 0) {
    errors.push('Choose at least one file.');
  }
  if (files.length > MAX_FILES) {
    errors.push(`You can upload at most ${MAX_FILES} files at once.`);
  }

  for (const file of files) {
    if (!file.name.toLowerCase().endsWith('.fit')) {
      errors.push(`${file.name}: only .fit files are supported.`);
    } else if (file.size > MAX_FILE_BYTES) {
      errors.push(`${file.name}: larger than ${MAX_FILE_BYTES / (1024 * 1024)} MB.`);
    }
  }

  return errors;
}
export function hasActiveJobs(jobs: readonly ImportJob[] | undefined): boolean {
  return (jobs ?? []).some((j) => j.status === 'Queued' || j.status === 'Processing');
}