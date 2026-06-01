import { getApolloServerClient } from "@/lib/apollo-rsc";
import { GET_TICKETS } from "@/graphql/queries";
import TicketList from "@/components/TicketList";
import type { SupportTicket } from "@/graphql/queries";
import Link from "next/link";

export const dynamic = "force-dynamic";

export default async function TicketsPage() {
  const client = await getApolloServerClient();
  const { data } = await client.query<{ tickets: SupportTicket[] }>({
    query: GET_TICKETS,
  });

  const tickets = data?.tickets ?? [];

  return (
    <main>
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "1.5rem" }}>
        <h1 style={{ margin: 0 }}>Support Tickets</h1>
        <nav>
          <Link href="/clients">Clients</Link>{" "}
          <Link href="/tickets">Tickets</Link>
        </nav>
      </div>
      <TicketList tickets={tickets} />
    </main>
  );
}
