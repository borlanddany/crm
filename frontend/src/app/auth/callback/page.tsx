"use client";

import { Suspense, useEffect } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { exchangeCodeForTokens, storeTokens } from "@/lib/auth";

function CallbackHandler() {
  const router = useRouter();
  const searchParams = useSearchParams();

  useEffect(() => {
    const code = searchParams.get("code");
    const error = searchParams.get("error");

    if (error || !code) {
      router.replace("/login");
      return;
    }

    exchangeCodeForTokens(code)
      .then((tokens) => {
        storeTokens(tokens);
        router.replace("/clients");
      })
      .catch(() => router.replace("/login"));
  }, [router, searchParams]);

  return (
    <p style={{ fontSize: "1.1rem", color: "#64748b" }}>Completing sign-in…</p>
  );
}

export default function AuthCallbackPage() {
  return (
    <main
      style={{
        display: "flex",
        justifyContent: "center",
        alignItems: "center",
        minHeight: "60vh",
      }}
    >
      <Suspense>
        <CallbackHandler />
      </Suspense>
    </main>
  );
}
