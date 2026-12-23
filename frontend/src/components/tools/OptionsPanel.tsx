import type { ToolOption } from "@/types";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Slider } from "@/components/ui/slider";
import { Switch } from "@/components/ui/switch";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";

interface Props {
  options: ToolOption[];
  values: Record<string, string | number | boolean>;
  onChange: (key: string, value: string | number | boolean) => void;
}

export function OptionsPanel({ options, values, onChange }: Props) {
  if (options.length === 0) return null;

  return (
    <div className="rounded-2xl border bg-white p-6 space-y-6">
      <h3 className="font-semibold text-slate-800">Options</h3>

      {options.map((opt) => (
        <div key={opt.key} className="space-y-2">
          <Label htmlFor={opt.key} className="text-sm font-medium">
            {opt.label}
            {opt.required && <span className="text-destructive ml-1">*</span>}
          </Label>

          {opt.type === "text" && (
            <Input
              id={opt.key}
              value={String(values[opt.key] ?? opt.defaultValue)}
              onChange={(e) => onChange(opt.key, e.target.value)}
              placeholder={opt.placeholder}
            />
          )}

          {opt.type === "number" && (
            <Input
              id={opt.key}
              type="number"
              value={Number(values[opt.key] ?? opt.defaultValue)}
              min={opt.min}
              max={opt.max}
              onChange={(e) => onChange(opt.key, Number(e.target.value))}
            />
          )}

          {opt.type === "slider" && (
            <div className="flex items-center gap-4">
              <Slider
                id={opt.key}
                min={opt.min}
                max={opt.max}
                step={opt.step}
                value={[Number(values[opt.key] ?? opt.defaultValue)]}
                onValueChange={([v]) => onChange(opt.key, v)}
                className="flex-1"
              />
              <span className="text-sm text-muted-foreground w-10 text-right">
                {Number(values[opt.key] ?? opt.defaultValue).toFixed(
                  (opt.step ?? 1) < 1 ? 2 : 0
                )}
              </span>
            </div>
          )}

          {opt.type === "select" && (
            <Select
              value={String(values[opt.key] ?? opt.defaultValue)}
              onValueChange={(v) => onChange(opt.key, v)}
            >
              <SelectTrigger id={opt.key}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {opt.choices?.map((c) => (
                  <SelectItem key={c.value} value={c.value}>
                    {c.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          )}

          {opt.type === "switch" && (
            <div className="flex items-center gap-3">
              <Switch
                id={opt.key}
                checked={Boolean(values[opt.key] ?? opt.defaultValue)}
                onCheckedChange={(checked) => onChange(opt.key, checked)}
              />
              <span className="text-sm text-muted-foreground">
                {Boolean(values[opt.key] ?? opt.defaultValue) ? "Enabled" : "Disabled"}
              </span>
            </div>
          )}
        </div>
      ))}
    </div>
  );
}
