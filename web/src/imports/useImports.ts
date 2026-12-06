import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { hasActiveJobs } from './importRules';
import type { ImportJob, ImportUploadResponse } from './importTypes';

const JOBS_KEY = ['imports'] as const;
const POLL_INTERVAL_MS = 2000;

async function fetchJobs(): Promise<ImportJob[]> {
  const response = await fetch('/api/imports');
  if (!response.ok) {
    throw new Error(`Could not load imports (${response.status}).`);
  }
  return response.json();
}

async function uploadFiles(files: File[]): Promise<ImportUploadResponse> {
  const form = new FormData();
  for (const file of files) {
    form.append('files', file); 
  }

  const response = await fetch('/api/imports', { method: 'POST', body: form });

  if (response.status === 202) {
    return response.json();
  }
  if (response.status === 400) {
    const problem = await response.json().catch(() => null);
    const messages: string[] = Object.values(problem?.errors ?? {}).flat() as string[];
    throw new Error(messages.join(' ') || 'The upload was rejected.');
  }
  if (response.status === 413) {
    throw new Error('The upload is too large.');
  }
  throw new Error(`Upload failed (${response.status}).`);
}

export function useImportJobs() {
  return useQuery({
    queryKey: JOBS_KEY,
    queryFn: fetchJobs,
    refetchInterval: (query) => (hasActiveJobs(query.state.data) ? POLL_INTERVAL_MS : false),
  });
}

export function useUploadFiles() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: uploadFiles,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: JOBS_KEY }),
  });
}