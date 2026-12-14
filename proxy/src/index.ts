// ChalkLess assistant proxy: two routes, an app token, a size cap and a rate limit.
import { LIMITS, checkMeasurementRequest, checkStepHelpRequest } from "./requests";
import { MEASUREMENT_SYSTEM, STEP_HELP_SYSTEM, measurementSchema, measurementUserMessage, stepHelpUserMessage } from "./prompts";
import { checkMeasurementResult, checkStepHelpAnswer } from "./results";
import { type ModelProvider, WorkersAiProvider } from "./provider";

export interface Env {
  AI: { run(model: string, input: Record<string, unknown>): Promise<unknown> };
  LIMITER: { limit(options: { key: string }): Promise<{ success: boolean }> };
  APP_TOKEN: string;
  PROVIDER: string;
  WORKERS_AI_MODEL: string;
}

const json = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json; charset=utf-8" } });

/** Compares without stopping at the first difference, so timing does not reveal the token. */
export function tokensMatch(given: string | null, expected: string | undefined): boolean {
  if (!given || !expected) return false;
  const a = new TextEncoder().encode(given);
  const b = new TextEncoder().encode(expected);
  let diff = a.length ^ b.length;
  for (let i = 0; i < Math.max(a.length, b.length); i++) diff |= (a[i] ?? 0) ^ (b[i] ?? 0);
  return diff === 0;
}

export function providerFor(env: Env): ModelProvider {
  if (env.PROVIDER === "workers-ai") return new WorkersAiProvider(env.AI, env.WORKERS_AI_MODEL);
  throw new Error(`Unknown provider ${env.PROVIDER}`);
}

async function readBody(request: Request): Promise<unknown> {
  const text = await request.text();
  if (new TextEncoder().encode(text).length > LIMITS.bodyBytes) throw new RangeError("too large");
  return JSON.parse(text);
}

export async function handle(request: Request, env: Env, provider: ModelProvider = providerFor(env)): Promise<Response> {
  const { pathname } = new URL(request.url);
  if (request.method !== "POST" || (pathname !== "/measurements" && pathname !== "/step-help"))
    return json(404, { error: "not found" });
  if (!tokensMatch(request.headers.get("x-chalkless-token"), env.APP_TOKEN)) return json(401, { error: "unauthorised" });
  const { success } = await env.LIMITER.limit({ key: pathname });
  if (!success) return json(429, { error: "too many requests, try again in a minute" });

  let body: unknown;
  try {
    body = await readBody(request);
  } catch (e) {
    return e instanceof RangeError ? json(413, { error: "request too large" }) : json(400, { error: "body must be JSON" });
  }

  try {
    if (pathname === "/measurements") {
      const req = checkMeasurementRequest(body);
      if (!req.ok) return json(400, { error: req.error });
      const raw = await provider.json(MEASUREMENT_SYSTEM, measurementUserMessage(req.value), measurementSchema(req.value));
      const result = checkMeasurementResult(req.value, raw);
      return result ? json(200, { ...result, unit: req.value.unit }) : json(502, { error: "assistant reply was not usable" });
    }
    const req = checkStepHelpRequest(body);
    if (!req.ok) return json(400, { error: req.error });
    const answer = checkStepHelpAnswer(await provider.text(STEP_HELP_SYSTEM, stepHelpUserMessage(req.value)));
    return answer ? json(200, { answer }) : json(502, { error: "assistant reply was not usable" });
  } catch {
    return json(503, { error: "assistant unavailable" });
  }
}

export default {
  fetch: (request: Request, env: Env) => handle(request, env),
} satisfies ExportedHandler<Env>;
