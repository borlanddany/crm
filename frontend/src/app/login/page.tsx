"use client";

import { useEffect } from "react";
import { buildPkceUrl } from "@/lib/auth";

/**
 * Login page – immediately redirects to the Keycloak PKCE login endpoint.
 * The actual token exchange happens in /api/auth/callback (handled by auth.ts helpers).
 */
export default function LoginPage() {
  useEffect(() => {
    buildPkceUrl().then((url) => {
      window.location.href = url;
    });
  }, []);

  return (
    <main style={{ display: "flex", justifyContent: "center", alignItems: "center", minHeight: "60vh" }}>
      <p style={{ fontSize: "1.1rem", color: "#64748b" }}>Redirecting to login…</p>
    </main>
  );
}
