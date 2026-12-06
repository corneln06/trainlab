import { useRef, useState, type DragEvent } from 'react';

interface DropZoneProps {
  onFiles: (files: File[]) => void;
  disabled?: boolean;
}

export function DropZone({ onFiles, disabled = false }: DropZoneProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [isDragging, setIsDragging] = useState(false);

  function handleDragOver(event: DragEvent<HTMLDivElement>) {
    event.preventDefault(); 
    if (!disabled) setIsDragging(true);
  }

  function handleDrop(event: DragEvent<HTMLDivElement>) {
    event.preventDefault();
    setIsDragging(false);
    if (disabled) return;
    onFiles(Array.from(event.dataTransfer.files));
  }

  return (
    <div
      onDragOver={handleDragOver}
      onDragLeave={() => setIsDragging(false)}
      onDrop={handleDrop}
      className={`flex flex-col items-center gap-3 rounded-box border-2 border-dashed p-10 text-center transition-colors ${
        isDragging ? 'border-primary bg-primary/10' : 'border-base-300'
      } ${disabled ? 'opacity-50' : ''}`}
    >
      <p className="text-lg font-medium">Drop your .fit files here</p>
      <p className="text-sm opacity-70">Up to 20 files, 20 MB each</p>

      <button
        type="button"
        className="btn btn-primary btn-sm"
        disabled={disabled}
        onClick={() => inputRef.current?.click()}
      >
        Choose files
      </button>

      <input
        ref={inputRef}
        type="file"
        accept=".fit"
        multiple
        hidden
        onChange={(event) => {
          onFiles(Array.from(event.target.files ?? []));
          event.target.value = ''; 
        }}
      />
    </div>
  );
}