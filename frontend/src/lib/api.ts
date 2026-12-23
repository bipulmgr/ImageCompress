import axios from "axios";
import type { ToolConfig } from "@/types";

const RAW_BASE_URL = import.meta.env.VITE_API_URL?.trim();
const BASE_URL = RAW_BASE_URL && RAW_BASE_URL.length > 0
  ? RAW_BASE_URL
  : import.meta.env.DEV
    ? "http://localhost:5067"
    : "";

function buildUrl(endpoint: string) {
  const base = BASE_URL.replace(/\/+$/, "");
  return `${base}${endpoint}`;
}

async function readErrorMessage(response: {
  status: number;
  statusText: string;
  data: unknown;
}) {
  const fallback = response.statusText || `Request failed with status ${response.status}`;
  const data = response.data;

  if (typeof data === "string") {
    return data.trim() || fallback;
  }

  if (data instanceof Blob) {
    try {
      const text = await data.text();
      if (!text.trim()) return fallback;
      try {
        const parsed = JSON.parse(text) as { message?: string; title?: string; detail?: string };
        return parsed.message ?? parsed.detail ?? parsed.title ?? text;
      } catch {
        return text;
      }
    } catch {
      return fallback;
    }
  }

  if (data && typeof data === "object") {
    const payload = data as { message?: string; title?: string; detail?: string; errors?: unknown };
    return payload.message ?? payload.detail ?? payload.title ?? fallback;
  }

  return fallback;
}

export async function processTool(
  tool: ToolConfig,
  files: File[],
  options: Record<string, string | number | boolean>
): Promise<{ blob?: Blob; filename?: string; json?: unknown }> {
  const form = new FormData();

  // Attach file(s)
  if (tool.multiFile) {
    files.forEach((f) => form.append("files", f));
  } else {
    form.append("file", files[0]);
  }

  // Build URL with query params if needed
  let url = buildUrl(tool.endpoint);
  if (tool.queryParams && Object.keys(options).length > 0) {
    const params = new URLSearchParams();
    Object.entries(options).forEach(([k, v]) => {
      if (v !== "" && v !== undefined && v !== null) params.set(k, String(v));
    });
    const qs = params.toString();
    if (qs) url += `?${qs}`;
  } else if (!tool.queryParams) {
    // Append non-file options as form fields
    Object.entries(options).forEach(([k, v]) => {
      if (v !== "" && v !== undefined) form.append(k, String(v));
    });
  }

  const response = await axios.post(url, form, {
    responseType: tool.outputType === "download" ? "blob" : "json",
    validateStatus: () => true,
  });

  if (response.status < 200 || response.status >= 300) {
    throw new Error(await readErrorMessage(response));
  }

  if (tool.outputType === "download") {
    const blob = response.data as Blob;
    const disposition: string = response.headers["content-disposition"] ?? "";
    const match = disposition.match(/filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/);
    const filename = match?.[1]?.replace(/['"]/g, "") ?? `result${tool.outputExtension ?? ""}`;
    return { blob, filename };
  }

  return { json: response.data };
}

export function downloadBlob(blob: Blob, filename: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = filename;
  document.body.appendChild(a);
  a.click();
  document.body.removeChild(a);
  URL.revokeObjectURL(url);
}
