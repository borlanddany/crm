import { cache } from "react";
import { cookies } from "next/headers";
import { createApolloClient } from "./apollo-client";

/**
 * Per-request Apollo client for React Server Components.
 * React.cache() ensures a single instance per request (deduplicates calls).
 * Reads the access_token cookie set after Keycloak PKCE login.
 */
export const getApolloServerClient = cache(async () => {
  const cookieStore = await cookies();
  const token = cookieStore.get("access_token")?.value;
  return createApolloClient(token);
});
