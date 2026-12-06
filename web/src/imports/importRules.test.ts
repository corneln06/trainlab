import { describe, expect, it } from 'vitest';
import { MAX_FILE_BYTES, hasActiveJobs, validateFiles } from './importRules';
import type { ImportJob, ImportStatus } from './importTypes';

const file = (name: string, size = 1000) => ({ name, size });

const job = (status: ImportStatus): ImportJob => ({
  id: crypto.randomUUID(),
  fileName: 'run.fit',
  status,
  error: null,
  createdAt: '2026-12-06T12:00:00Z',
  finishedAt: null,
});

describe('validateFiles', () => {
  it('accepts a normal selection', () => {
    expect(validateFiles([file('run.fit'), file('RIDE.FIT')])).toEqual([]);
  });

  it.each([
    ['no files', []],
    ['too many files', Array.from({ length: 21 }, (_, i) => file(`f${i}.fit`))],
    ['wrong extension', [file('notes.txt')]],
    ['too large', [file('big.fit', MAX_FILE_BYTES + 1)]],
  ])('rejects %s', (_label, files) => {
    expect(validateFiles(files).length).toBeGreaterThan(0);
  });
});

describe('hasActiveJobs', () => {
  it.each<[string, ImportStatus[], boolean]>([
    ['no jobs', [], false],
    ['all finished', ['Completed', 'Failed'], false],
    ['one queued', ['Completed', 'Queued'], true],
    ['one processing', ['Processing'], true],
  ])('%s → %s', (_label, statuses, expected) => {
    expect(hasActiveJobs(statuses.map(job))).toBe(expected);
  });

  it('is false while the list has not loaded', () => {
    expect(hasActiveJobs(undefined)).toBe(false);
  });
});