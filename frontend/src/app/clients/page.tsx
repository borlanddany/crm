import { getApolloServerClient } from "@/lib/apollo-rsc";
import { GET_CLIENTS } from "@/graphql/queries";
import ClientList from "@/components/ClientList";
import type { Client } from "@/graphql/queries";
import Link from "next/link";

export const dynamic = "force-dynamic";

/**
 * Server Component — data is fetched on the server via Apollo RSC client.
 * Suspense-safe: Next.js 16 will stream the page once the promise resolves.
 */
export default async function ClientsPage() {
  const client = await getApolloServerClient();
  const { data } = await client.query<{ clients: Client[] }>({
    query: GET_CLIENTS,
  });

  const clients = data?.clients ?? [];

  return (
    <main>
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "1.5rem" }}>
        <h1 style={{ margin: 0 }}>Clients</h1>
        <nav>
          <Link href="/clients">Clients</Link>{" "}
          <Link href="/tickets">Tickets</Link>
        </nav>
      </div>
      <ClientList clients={clients} />
    </main>
  );
}
