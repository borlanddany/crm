import { HttpLink, from } from "@apollo/client";
import { ApolloClient, InMemoryCache } from "@apollo/client-integration-nextjs";
import { setContext } from "@apollo/client/link/context";
import { getAccessToken } from "./auth";

export function createApolloClient(serverAccessToken?: string) {
  const httpLink = new HttpLink({
    // Server-side: use the direct backend URL (avoids going through the proxy)
    // Client-side: use the /api/graphql rewrite defined in next.config.ts
    uri:
      typeof window === "undefined"
        ? (process.env.GRAPHQL_API_URL ?? "http://localhost:5000/graphql")
        : (process.env.NEXT_PUBLIC_GRAPHQL_URL ?? "/api/graphql"),
    fetchOptions: {
      // Allow Next.js fetch cache controls per-request
      cache: "no-store",
    },
  });

  const authLink = setContext((_, { headers }) => {
    const token =
      serverAccessToken ??
      (typeof window !== "undefined" ? getAccessToken() : null);
    return {
      headers: {
        ...headers,
        ...(token ? { authorization: `Bearer ${token}` } : {}),
      },
    };
  });

  return new ApolloClient({
    link: from([authLink, httpLink]),
    cache: new InMemoryCache(),
    defaultOptions: {
      watchQuery: { fetchPolicy: "cache-and-network" },
      query: { fetchPolicy: "network-only" },
    },
  });
}

