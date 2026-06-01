"use client";

import { ApolloNextAppProvider } from "@apollo/client-integration-nextjs";
import { createApolloClient } from "@/lib/apollo-client";

/**
 * Client-side ApolloProvider wrapper using ApolloNextAppProvider.
 * Manages the client singleton and supports both browser and SSR rendering.
 */
export function ApolloWrapper({ children }: { children: React.ReactNode }) {
  return (
    <ApolloNextAppProvider makeClient={createApolloClient}>
      {children}
    </ApolloNextAppProvider>
  );
}

export default ApolloWrapper;
