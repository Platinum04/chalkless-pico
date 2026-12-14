import { describe, expect, it } from "vitest";
import { type Env, handle, tokensMatch } from "../src/index";
import type { ModelProvider } from "../src/provider";
import { workersAiReply } from "../src/provider";
import { checkMeasurementRequest, checkStepHelpRequest } from "../src/requests";
import { checkMeasurementResult } from "../src/results";
import { measurementSchema } from "../src/prompts";

const fields = [
  { name: "Neck", min: 28, max: 60 },
  { name: "Chest", min: 70, max: 150 },
];
const measurementBody = { garment: "Buba", unit: "cm", fields, text: "neck forty, chest a hundred" };

function env(overrides: Partial<Env> = {}, allow = true): Env {
  return {
    AI: { run: async () => ({}) },
    LIMITER: { limit: async () => ({ success: allow }) },
    APP_TOKEN: "secret-token",
    PROVIDER: "workers-ai",
    WORKERS_AI_MODEL: "test-model",
    ...overrides,
  };
}

function fakeProvider(jsonReply: unknown, textReply = ""): ModelProvider {
  return { json: async () => jsonReply, text: async () => textReply };
}

function post(path: string, body: unknown, token = "secret-token"): Request {
  return new Request(`https://proxy.test${path}`, {
    method: "POST",
    headers: { "content-type": "application/json", "x-chalkless-token": token },
    body: typeof body === "string" ? body : JSON.stringify(body),
  });
}

describe("request checks", () => {
  it("accepts a valid measurement request", () => {
    expect(checkMeasurementRequest(measurementBody).ok).toBe(true);
  });
  it("rejects duplicate fields, bad units and bad limits", () => {
    expect(checkMeasurementRequest({ ...measurementBody, unit: "mm" }).ok).toBe(false);
    expect(checkMeasurementRequest({ ...measurementBody, fields: [fields[0], fields[0]] }).ok).toBe(false);
    expect(checkMeasurementRequest({ ...measurementBody, fields: [{ name: "Neck", min: 60, max: 28 }] }).ok).toBe(false);
    expect(checkMeasurementRequest({ ...measurementBody, text: "  " }).ok).toBe(false);
  });
  it("rejects empty or oversized step help", () => {
    expect(checkStepHelpRequest({ plan: "Step 1", question: "" }).ok).toBe(false);
    expect(checkStepHelpRequest({ plan: "x".repeat(9000), question: "why?" }).ok).toBe(false);
    expect(checkStepHelpRequest({ plan: "Step 1: fold", question: "why?" }).ok).toBe(true);
  });
});

describe("measurement results", () => {
  const req = (checkMeasurementRequest(measurementBody) as { ok: true; value: any }).value;

  it("keeps numbers as given and flags out-of-range values without changing them", () => {
    const r = checkMeasurementResult(req, { values: { Neck: 40, Chest: 200 }, unsure: [] });
    expect(r).toEqual({ values: { Neck: 40, Chest: 200 }, unsure: [], outOfRange: ["Chest"] });
  });
  it("turns missing or non-numeric values into null and marks them unsure", () => {
    const r = checkMeasurementResult(req, { values: { Neck: "forty" }, unsure: ["Ghost"] });
    expect(r?.values).toEqual({ Neck: null, Chest: null });
    expect(r?.unsure).toEqual(["Neck"]);
  });
  it("parses JSON text, including fenced JSON", () => {
    const r = checkMeasurementResult(req, '```json\n{"values":{"Neck":40.5,"Chest":null},"unsure":["Chest"]}\n```');
    expect(r?.values).toEqual({ Neck: 40.5, Chest: null });
    expect(r?.unsure).toEqual(["Chest"]);
  });
  it("returns null for unusable replies", () => {
    expect(checkMeasurementResult(req, "not json")).toBeNull();
    expect(checkMeasurementResult(req, { unsure: [] })).toBeNull();
  });
  it("builds a schema with one nullable number per field", () => {
    const schema = measurementSchema(req) as any;
    expect(schema.properties.values.required).toEqual(["Neck", "Chest"]);
    expect(schema.properties.values.properties.Neck).toEqual({ type: ["number", "null"] });
  });
});

describe("routes", () => {
  it("rejects a wrong token, unknown routes and GET", async () => {
    expect((await handle(post("/measurements", measurementBody, "wrong"), env(), fakeProvider({}))).status).toBe(401);
    expect((await handle(post("/other", {}), env(), fakeProvider({}))).status).toBe(404);
    expect((await handle(new Request("https://proxy.test/measurements"), env(), fakeProvider({}))).status).toBe(404);
  });
  it("returns 429 when the rate limit is hit", async () => {
    expect((await handle(post("/measurements", measurementBody), env({}, false), fakeProvider({}))).status).toBe(429);
  });
  it("returns 400 for bad JSON and 413 for oversized bodies", async () => {
    expect((await handle(post("/measurements", "{nope"), env(), fakeProvider({}))).status).toBe(400);
    expect((await handle(post("/step-help", { plan: "x".repeat(20000), question: "?" }), env(), fakeProvider({}))).status).toBe(413);
  });
  it("returns checked measurement values", async () => {
    const res = await handle(post("/measurements", measurementBody), env(), fakeProvider({ values: { Neck: 40, Chest: 100 }, unsure: [] }));
    expect(res.status).toBe(200);
    expect(await res.json()).toEqual({ values: { Neck: 40, Chest: 100 }, unsure: [], outOfRange: [], unit: "cm" });
  });
  it("returns a step help answer", async () => {
    const res = await handle(post("/step-help", { plan: "Step 1: Fold the fabric in half.", question: "How do I fold it?" }), env(), fakeProvider(null, "Fold the fabric in half."));
    expect(await res.json()).toEqual({ answer: "Fold the fabric in half." });
  });
  it("returns 502 for an unusable reply and 503 when the model fails", async () => {
    expect((await handle(post("/measurements", measurementBody), env(), fakeProvider("garbage"))).status).toBe(502);
    const failing: ModelProvider = { json: async () => { throw new Error("down"); }, text: async () => { throw new Error("down"); } };
    expect((await handle(post("/step-help", { plan: "p", question: "q" }), env(), failing)).status).toBe(503);
  });
});

describe("helpers", () => {
  it("compares tokens exactly", () => {
    expect(tokensMatch("abc", "abc")).toBe(true);
    expect(tokensMatch("abd", "abc")).toBe(false);
    expect(tokensMatch("ab", "abc")).toBe(false);
    expect(tokensMatch(null, "abc")).toBe(false);
    expect(tokensMatch("abc", undefined)).toBe(false);
  });
  it("reads both Workers AI reply shapes", () => {
    expect(workersAiReply({ response: { a: 1 } })).toEqual({ a: 1 });
    expect(workersAiReply({ choices: [{ message: { content: "hi" } }] })).toBe("hi");
  });
});
