import { useState, useCallback } from "react";
import { useParams, Link, Navigate } from "react-router-dom";
import { ArrowLeft, AlertCircle, Loader2 } from "lucide-react";
import { getToolBySlug } from "@/lib/tools";
import { processTool } from "@/lib/api";
import { cn } from "@/lib/utils";
import type { UploadedFile } from "@/types";
import { FileDropzone } from "@/components/tools/FileDropzone";
import { OptionsPanel } from "@/components/tools/OptionsPanel";
import { ResultSection } from "@/components/tools/ResultSection";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Progress } from "@/components/ui/progress";

type Status = "idle" | "processing" | "done" | "error";

export function ToolPage() {
  const { slug } = useParams<{ slug: string }>();
  const tool = getToolBySlug(slug ?? "");

  const [uploadedFiles, setUploadedFiles] = useState<UploadedFile[]>([]);
  const [optionValues, setOptionValues] = useState<Record<string, string | number | boolean>>(() =>
    Object.fromEntries((tool?.options ?? []).map((o) => [o.key, o.defaultValue]))
  );
  const [status, setStatus] = useState<Status>("idle");
  const [progress, setProgress] = useState(0);
  const [result, setResult] = useState<{ blob?: Blob; filename?: string; json?: unknown } | null>(null);
  const [errorMsg, setErrorMsg] = useState("");

  const handleFilesAdded = useCallback((files: File[]) => {
    const newFiles: UploadedFile[] = files.map((f) => ({
      id: `${f.name}-${f.lastModified}-${Math.random()}`,
      file: f,
      preview: f.type.startsWith("image/") ? URL.createObjectURL(f) : undefined,
    }));
    setUploadedFiles((prev) =>
      tool?.multiFile ? [...prev, ...newFiles] : newFiles
    );
  }, [tool]);

  const handleFileRemove = useCallback((id: string) => {
    setUploadedFiles((prev) => {
      const file = prev.find((f) => f.id === id);
      if (file?.preview) URL.revokeObjectURL(file.preview);
      return prev.filter((f) => f.id !== id);
    });
  }, []);

  const handleOptionChange = useCallback((key: string, value: string | number | boolean) => {
    setOptionValues((prev) => ({ ...prev, [key]: value }));
  }, []);

  const canProcess = uploadedFiles.length > 0;

  const handleProcess = async () => {
    if (!tool || !canProcess) return;

    setStatus("processing");
    setProgress(30);
    setErrorMsg("");

    try {
      setProgress(60);
      const res = await processTool(
        tool,
        uploadedFiles.map((f) => f.file),
        optionValues
      );
      setProgress(100);
      setResult(res);
      setStatus("done");
    } catch (err: unknown) {
      const message = err instanceof Error ? err.message : "An unexpected error occurred.";
      setErrorMsg(message);
      setStatus("error");
    }
  };

  const handleReset = () => {
    uploadedFiles.forEach((f) => { if (f.preview) URL.revokeObjectURL(f.preview); });
    setUploadedFiles([]);
    setResult(null);
    setStatus("idle");
    setProgress(0);
    setErrorMsg("");
  };

  if (!tool) return <Navigate to="/" replace />;

  const CATEGORY_LABELS: Record<string, string> = {
    organize: "Organize PDF",
    optimize: "Optimize PDF",
    edit: "Edit PDF",
    security: "PDF Security",
    convert: "Convert PDF",
    image: "Image Tools",
  };

  return (
    <div className="container mx-auto px-4 py-8 max-w-3xl">
      {/* Breadcrumb */}
      <div className="flex items-center gap-2 text-sm text-muted-foreground mb-6">
        <Link to="/" className="hover:text-primary transition-colors flex items-center gap-1">
          <ArrowLeft className="w-3.5 h-3.5" />
          All Tools
        </Link>
        <span>/</span>
        <span>{CATEGORY_LABELS[tool.category] ?? tool.category}</span>
        <span>/</span>
        <span className="text-foreground font-medium">{tool.name}</span>
      </div>

      {/* Hero */}
      <div className="mb-8">
        <div className="flex items-center gap-4 mb-3">
          <div className={cn("flex items-center justify-center w-14 h-14 rounded-2xl text-3xl", tool.color)}>
            {tool.icon}
          </div>
          <div>
            <div className="flex items-center gap-2">
              <h1 className="text-2xl font-bold">{tool.name}</h1>
              <Badge variant="secondary" className="capitalize">{tool.category}</Badge>
            </div>
            <p className="text-muted-foreground">{tool.description}</p>
          </div>
        </div>
        <p className="text-sm text-muted-foreground bg-slate-50 border rounded-xl px-4 py-3">
          {tool.longDescription}
        </p>
        {tool.note && (
          <p className="text-xs text-amber-700 bg-amber-50 border border-amber-200 rounded-xl px-4 py-3 mt-2 flex items-start gap-2">
            <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
            {tool.note}
          </p>
        )}
      </div>

      {/* Main content */}
      {status === "done" && result ? (
        <ResultSection
          blob={result.blob}
          filename={result.filename}
          json={result.json}
          onReset={handleReset}
        />
      ) : (
        <div className="space-y-6">
          {/* Drop zone */}
          <FileDropzone
            uploadedFiles={uploadedFiles}
            onFilesAdded={handleFilesAdded}
            onFileRemove={handleFileRemove}
            acceptedTypes={tool.acceptedTypes}
            maxFiles={tool.maxFiles}
            multiFile={tool.multiFile}
          />

          {/* Options */}
          <OptionsPanel
            options={tool.options}
            values={optionValues}
            onChange={handleOptionChange}
          />

          {/* Error */}
          {status === "error" && (
            <div className="flex items-start gap-3 p-4 rounded-xl border border-destructive/30 bg-destructive/5 text-destructive">
              <AlertCircle className="w-5 h-5 shrink-0 mt-0.5" />
              <p className="text-sm">{errorMsg}</p>
            </div>
          )}

          {/* Progress */}
          {status === "processing" && (
            <Progress value={progress} className="h-2" />
          )}

          {/* Process button */}
          <Button
            size="lg"
            className="w-full text-base font-semibold h-12"
            disabled={!canProcess || status === "processing"}
            onClick={handleProcess}
          >
            {status === "processing" ? (
              <>
                <Loader2 className="w-4 h-4 animate-spin mr-2" />
                Processing…
              </>
            ) : (
              `${tool.name} →`
            )}
          </Button>
        </div>
      )}
    </div>
  );
}
