// Checks what ChalkLess sends before anything reaches a model.
// The proxy only accepts these two request shapes; it never forwards a free-form prompt.

export const LIMITS = {
  bodyBytes: 16_000,
  garmentChars: 60,
  fieldNameChars: 40,
  fields: 16,
  textChars: 1_000,
  questionChars: 500,
  planChars: 8_000,
} as const;

export interface MeasurementField {
  name: string;
  min: number;
  max: number;
}

export interface MeasurementRequest {
  garment: string;
  unit: "cm" | "in";
  fields: MeasurementField[];
  text: string;
}

export interface StepHelpRequest {
  plan: string;
  question: string;
}

export type Checked<T> = { ok: true; value: T } | { ok: false; error: string };

const isRecord = (v: unknown): v is Record<string, unknown> =>
  typeof v === "object" && v !== null && !Array.isArray(v);

function shortText(v: unknown, max: number, label: string): Checked<string> {
  if (typeof v !== "string") return { ok: false, error: `${label} must be text` };
  const trimmed = v.trim();
  if (!trimmed) return { ok: false, error: `${label} is empty` };
  if (trimmed.length > max) return { ok: false, error: `${label} is longer than ${max} characters` };
  return { ok: true, value: trimmed };
}

export function checkMeasurementRequest(body: unknown): Checked<MeasurementRequest> {
  if (!isRecord(body)) return { ok: false, error: "body must be a JSON object" };
  const garment = shortText(body.garment, LIMITS.garmentChars, "garment");
  if (!garment.ok) return garment;
  if (body.unit !== "cm" && body.unit !== "in") return { ok: false, error: "unit must be cm or in" };
  const text = shortText(body.text, LIMITS.textChars, "text");
  if (!text.ok) return text;
  if (!Array.isArray(body.fields) || body.fields.length === 0 || body.fields.length > LIMITS.fields)
    return { ok: false, error: `fields must list 1 to ${LIMITS.fields} measurements` };

  const fields: MeasurementField[] = [];
  const seen = new Set<string>();
  for (const f of body.fields) {
    if (!isRecord(f)) return { ok: false, error: "each field must be an object" };
    const name = shortText(f.name, LIMITS.fieldNameChars, "field name");
    if (!name.ok) return name;
    const key = name.value.toLowerCase();
    if (seen.has(key)) return { ok: false, error: `field ${name.value} is listed twice` };
    seen.add(key);
    const { min, max } = f;
    if (typeof min !== "number" || typeof max !== "number" || !Number.isFinite(min) || !Number.isFinite(max) || min > max)
      return { ok: false, error: `field ${name.value} needs a numeric min and max` };
    fields.push({ name: name.value, min, max });
  }
  return { ok: true, value: { garment: garment.value, unit: body.unit, fields, text: text.value } };
}

export function checkStepHelpRequest(body: unknown): Checked<StepHelpRequest> {
  if (!isRecord(body)) return { ok: false, error: "body must be a JSON object" };
  const plan = shortText(body.plan, LIMITS.planChars, "plan");
  if (!plan.ok) return plan;
  const question = shortText(body.question, LIMITS.questionChars, "question");
  if (!question.ok) return question;
  return { ok: true, value: { plan: plan.value, question: question.value } };
}
