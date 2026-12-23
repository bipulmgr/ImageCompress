export type ToolCategory =
  | "organize"
  | "optimize"
  | "convert"
  | "security"
  | "edit"
  | "image";

export type OptionType = "text" | "number" | "select" | "slider" | "switch" | "page-list";

export interface ToolOption {
  key: string;
  label: string;
  type: OptionType;
  defaultValue: string | number | boolean;
  min?: number;
  max?: number;
  step?: number;
  choices?: { value: string; label: string }[];
  placeholder?: string;
  required?: boolean;
}

export interface ToolConfig {
  id: string;
  slug: string;
  name: string;
  description: string;
  longDescription: string;
  icon: string;           // emoji
  color: string;          // tailwind bg class
  textColor: string;      // tailwind text class
  gradientFrom?: string;
  gradientTo?: string;
  category: ToolCategory;
  endpoint: string;
  acceptedTypes: string;  // mime types, e.g. "application/pdf"
  acceptedExtensions: string; // e.g. ".pdf"
  maxFiles: number;
  multiFile: boolean;     // whether multiple files go in one request
  outputType: "download" | "json";
  outputMimeType?: string;
  outputExtension?: string;
  options: ToolOption[];
  queryParams?: boolean;  // options sent as query params (vs form fields)
  note?: string;
}

export interface ProcessedFile {
  name: string;
  url: string;
  size: number;
  mimeType: string;
}

export interface UploadedFile {
  id: string;
  file: File;
  preview?: string;
}
