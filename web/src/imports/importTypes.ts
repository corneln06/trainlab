export type ImportStatus = 'Queued' | 'Processing' | 'Completed' | 'Failed';
export type ImportFileOutcome = 'Queued' | 'Duplicate' | 'Rejected';

export interface ImportJob {
  id: string;
  fileName: string;
  status: ImportStatus;
  error: string | null;
  createdAt: string;
  finishedAt: string | null;
}

export interface ImportFileResult {
  fileName: string;
  outcome: ImportFileOutcome;
  jobId: string | null;
  reason: string | null;
}

export interface ImportUploadResponse {
  files: ImportFileResult[];
}