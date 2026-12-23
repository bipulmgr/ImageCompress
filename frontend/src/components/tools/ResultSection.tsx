import { CheckCircle2, Download, RefreshCcw } from "lucide-react";
import { Button } from "@/components/ui/button";
import { downloadBlob } from "@/lib/api";

interface Props {
  blob?: Blob;
  filename?: string;
  json?: unknown;
  onReset: () => void;
}

export function ResultSection({ blob, filename, json, onReset }: Props) {
  const handleDownload = () => {
    if (blob && filename) downloadBlob(blob, filename);
  };

  return (
    <div className="rounded-2xl border-2 border-green-200 bg-green-50 p-8 text-center space-y-6">
      <div className="flex flex-col items-center gap-3">
        <div className="flex items-center justify-center w-16 h-16 rounded-full bg-green-100 text-green-600">
          <CheckCircle2 className="w-8 h-8" />
        </div>
        <div>
          <h3 className="text-lg font-semibold text-green-800">Processing complete!</h3>
          {filename && (
            <p className="text-sm text-green-700 mt-1">{filename}</p>
          )}
        </div>
      </div>

      {/* JSON result display */}
      {json != null && (
        <div className="rounded-xl bg-white border border-green-200 p-4 text-left max-h-80 overflow-y-auto">
          <pre className="text-xs text-slate-700 whitespace-pre-wrap break-words font-mono">
            {typeof json === "object" ? JSON.stringify(json, null, 2) : String(json)}
          </pre>
        </div>
      )}

      <div className="flex flex-col sm:flex-row gap-3 justify-center">
        {blob && (
          <Button size="lg" onClick={handleDownload} className="gap-2">
            <Download className="w-4 h-4" />
            Download {filename}
          </Button>
        )}
        <Button size="lg" variant="outline" onClick={onReset} className="gap-2">
          <RefreshCcw className="w-4 h-4" />
          Process another file
        </Button>
      </div>
    </div>
  );
}
