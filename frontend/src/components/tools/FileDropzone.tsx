import { useCallback } from "react";
import { useDropzone } from "react-dropzone";
import { Upload, X, FileText, Image } from "lucide-react";
import { cn, formatBytes } from "@/lib/utils";
import type { UploadedFile } from "@/types";

interface Props {
  uploadedFiles: UploadedFile[];
  onFilesAdded: (files: File[]) => void;
  onFileRemove: (id: string) => void;
  acceptedTypes: string;
  maxFiles: number;
  multiFile: boolean;
}

export function FileDropzone({
  uploadedFiles,
  onFilesAdded,
  onFileRemove,
  acceptedTypes,
  maxFiles,
  multiFile,
}: Props) {
  const onDrop = useCallback(
    (accepted: File[]) => {
      onFilesAdded(multiFile ? accepted : [accepted[0]]);
    },
    [onFilesAdded, multiFile]
  );

  const { getRootProps, getInputProps, isDragActive } = useDropzone({
    onDrop,
    accept: acceptedTypes
      ? Object.fromEntries(acceptedTypes.split(",").map((t) => [t.trim(), []]))
      : undefined,
    maxFiles: multiFile ? maxFiles : 1,
    multiple: multiFile,
  });

  const isImage = (type: string) => type.startsWith("image/");

  return (
    <div className="space-y-4">
      <div
        {...getRootProps()}
        className={cn(
          "relative border-2 border-dashed rounded-2xl p-12 text-center cursor-pointer transition-all duration-200",
          isDragActive
            ? "border-primary bg-primary/5 scale-[1.01]"
            : "border-slate-200 hover:border-primary hover:bg-primary/5 bg-slate-50"
        )}
      >
        <input {...getInputProps()} />

        <div className="flex flex-col items-center gap-4">
          <div className={cn(
            "flex items-center justify-center w-16 h-16 rounded-full transition-colors",
            isDragActive ? "bg-primary/10 text-primary" : "bg-slate-200 text-slate-500"
          )}>
            <Upload className="w-7 h-7" />
          </div>

          {isDragActive ? (
            <p className="text-lg font-semibold text-primary">Drop files here…</p>
          ) : (
            <>
              <div>
                <p className="text-base font-semibold text-slate-700">
                  Drag & drop {multiFile ? "files" : "a file"} here
                </p>
                <p className="text-sm text-muted-foreground mt-1">
                  or click to browse
                </p>
              </div>
              <p className="text-xs text-muted-foreground">
                {acceptedTypes.split(",").join(", ")} · Max {maxFiles} file{maxFiles > 1 ? "s" : ""}
              </p>
            </>
          )}
        </div>
      </div>

      {/* File list */}
      {uploadedFiles.length > 0 && (
        <ul className="space-y-2">
          {uploadedFiles.map((uf) => (
            <li
              key={uf.id}
              className="flex items-center gap-3 p-3 rounded-xl border bg-white shadow-sm"
            >
              {uf.preview ? (
                <img src={uf.preview} alt={uf.file.name} className="w-10 h-10 object-cover rounded-lg" />
              ) : (
                <div className="flex items-center justify-center w-10 h-10 rounded-lg bg-slate-100 text-slate-500">
                  {isImage(uf.file.type) ? <Image className="w-5 h-5" /> : <FileText className="w-5 h-5" />}
                </div>
              )}

              <div className="flex-1 min-w-0">
                <p className="text-sm font-medium truncate">{uf.file.name}</p>
                <p className="text-xs text-muted-foreground">{formatBytes(uf.file.size)}</p>
              </div>

              <button
                onClick={() => onFileRemove(uf.id)}
                className="p-1 rounded-full hover:bg-destructive/10 text-muted-foreground hover:text-destructive transition-colors"
                aria-label="Remove file"
              >
                <X className="w-4 h-4" />
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
