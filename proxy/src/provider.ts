// The one place that talks to a model. Swap the provider here; routes and checks stay the same.

export interface ModelProvider {
  /** Returns the model's JSON reply (already parsed when the provider can), or text to parse. */
  json(system: string, user: string, schema: Record<string, unknown>): Promise<unknown>;
  text(system: string, user: string): Promise<string>;
}

interface WorkersAiBinding {
  run(model: string, input: Record<string, unknown>): Promise<unknown>;
}

/** Pulls the reply out of the two response shapes Workers AI documents: `{ response }` and OpenAI-style `choices`. */
export function workersAiReply(result: unknown): unknown {
  if (typeof result !== "object" || result === null) return result;
  const r = result as Record<string, unknown>;
  if ("response" in r) return r.response;
  const choices = r.choices;
  if (Array.isArray(choices) && choices.length > 0) {
    const message = (choices[0] as Record<string, unknown>)?.message as Record<string, unknown> | undefined;
    return message?.content;
  }
  return undefined;
}

export class WorkersAiProvider implements ModelProvider {
  constructor(private readonly ai: WorkersAiBinding, private readonly model: string) {}

  async json(system: string, user: string, schema: Record<string, unknown>): Promise<unknown> {
    const result = await this.ai.run(this.model, {
      messages: [
        { role: "system", content: system },
        { role: "user", content: user },
      ],
      response_format: { type: "json_schema", json_schema: schema },
      max_tokens: 600,
    });
    return workersAiReply(result);
  }

  async text(system: string, user: string): Promise<string> {
    const result = await this.ai.run(this.model, {
      messages: [
        { role: "system", content: system },
        { role: "user", content: user },
      ],
      max_tokens: 400,
    });
    const reply = workersAiReply(result);
    return typeof reply === "string" ? reply : "";
  }
}
