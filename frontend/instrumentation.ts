import { NodeSDK } from "@opentelemetry/sdk-node";
import { OTLPTraceExporter } from "@opentelemetry/exporter-trace-otlp-http";
import { HttpInstrumentation } from "@opentelemetry/instrumentation-http";
import { ConsoleSpanExporter } from "@opentelemetry/sdk-trace-node";
import { Resource } from "@opentelemetry/resources";
import { ATTR_SERVICE_NAME } from "@opentelemetry/semantic-conventions";

/**
 * Next.js instrumentation hook — runs once in the Node.js server process.
 * Only initialises OTEL when running on the server (not in the browser or Edge runtime).
 */
export async function register(): Promise<void> {
  if (process.env.NEXT_RUNTIME !== "nodejs") {
    return;
  }

  const otlpEndpoint =
    process.env.OTEL_EXPORTER_OTLP_ENDPOINT ?? "http://localhost:4318";

  const traceExporter = otlpEndpoint.startsWith("http")
    ? new OTLPTraceExporter({
        url: `${otlpEndpoint}/v1/traces`,
        headers: {},
      })
    : new ConsoleSpanExporter();

  const sdk = new NodeSDK({
    resource: new Resource({
      [ATTR_SERVICE_NAME]:
        process.env.OTEL_SERVICE_NAME ?? "crm-frontend",
    }),
    traceExporter,
    instrumentations: [
      new HttpInstrumentation({
        // Ignore Next.js internal health / prefetch requests
        ignoreIncomingRequestHook: (req) =>
          req.url?.startsWith("/_next") ?? false,
      }),
    ],
  });

  sdk.start();
}
