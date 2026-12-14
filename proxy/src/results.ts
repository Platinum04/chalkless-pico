// Checks model output before it goes back to ChalkLess. Nothing here clamps or "fixes" a value:
// out-of-range numbers are passed through and flagged, and the app's own validation decides.
import type { MeasurementRequest } from "./requests";

export interface MeasurementResult {
  values: Record<string, number | null>;
  unsure: string[];
  outOfRange: string[];
}

export function parseModelJson(raw: unknown): unknown {
  if (typeof raw !== "string") return raw;
  const text = raw.trim().replace(/^```(?:json)?\s*/i, "").replace(/```$/, "").trim();
  try {
    return JSON.parse(text);
  } catch {
    return undefined;
  }
}

export function checkMeasurementResult(req: MeasurementRequest, raw: unknown): MeasurementResult | null {
  const parsed = parseModelJson(raw);
  if (typeof parsed !== "object" || parsed === null) return null;
  const record = parsed as Record<string, unknown>;
  const valuesIn = typeof record.values === "object" && record.values !== null ? (record.values as Record<string, unknown>) : null;
  if (!valuesIn) return null;

  const values: Record<string, number | null> = {};
  const unsure = new Set<string>();
  const outOfRange: string[] = [];
  for (const field of req.fields) {
    const v = valuesIn[field.name];
    if (typeof v === "number" && Number.isFinite(v)) {
      values[field.name] = v;
      if (v < field.min || v > field.max) outOfRange.push(field.name);
    } else {
      values[field.name] = null;
      if (v !== null && v !== undefined) unsure.add(field.name); // the model returned something that is not a number
    }
  }
  const known = new Set(req.fields.map((f) => f.name));
  if (Array.isArray(record.unsure))
    for (const name of record.unsure) if (typeof name === "string" && known.has(name)) unsure.add(name);
  return { values, unsure: [...unsure], outOfRange };
}

export function checkStepHelpAnswer(raw: unknown): string | null {
  if (typeof raw !== "string") return null;
  const answer = raw.trim();
  if (!answer) return null;
  return answer.length > 800 ? `${answer.slice(0, 797)}...` : answer;
}
