/**
 * PKCE (Proof Key for Code Exchange) helpers for Keycloak OIDC.
 *
 * Flow:
 * 1. `buildPkceUrl()` — generate code_verifier/challenge, store verifier in
 *    sessionStorage, return the Keycloak authorisation URL.
 * 2. After redirect back with `?code=…`, call `exchangeCodeForTokens()` to
 *    complete the exchange using the stored verifier.
 */

const KEYCLOAK_URL =
  process.env.NEXT_PUBLIC_KEYCLOAK_URL ?? "http://localhost:8080";
const REALM = process.env.NEXT_PUBLIC_KEYCLOAK_REALM ?? "crm";
const CLIENT_ID =
  process.env.NEXT_PUBLIC_KEYCLOAK_CLIENT_ID ?? "crm-frontend";
const REDIRECT_URI =
  typeof window !== "undefined"
    ? `${window.location.origin}/auth/callback`
    : "http://localhost:3000/auth/callback";

const VERIFIER_KEY = "pkce_code_verifier";

// ── Crypto helpers ─────────────────────────────────────────────────────────────

function base64urlEncode(buffer: ArrayBuffer): string {
  return btoa(String.fromCharCode(...new Uint8Array(buffer)))
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");
}

async function generateCodeVerifier(): Promise<string> {
  const bytes = crypto.getRandomValues(new Uint8Array(64));
  return base64urlEncode(bytes.buffer);
}

async function generateCodeChallenge(verifier: string): Promise<string> {
  const encoded = new TextEncoder().encode(verifier);
  const digest = await crypto.subtle.digest("SHA-256", encoded);
  return base64urlEncode(digest);
}

// ── Public API ─────────────────────────────────────────────────────────────────

export interface TokenResponse {
  access_token: string;
  refresh_token: string;
  id_token: string;
  expires_in: number;
  token_type: string;
}

/**
 * Builds the Keycloak authorisation URL and stores the code_verifier for later.
 * Call this before redirecting the user to Keycloak.
 */
export async function buildPkceUrl(): Promise<string> {
  const verifier = await generateCodeVerifier();
  const challenge = await generateCodeChallenge(verifier);

  sessionStorage.setItem(VERIFIER_KEY, verifier);

  const state = base64urlEncode(crypto.getRandomValues(new Uint8Array(16)).buffer);
  const nonce = base64urlEncode(crypto.getRandomValues(new Uint8Array(16)).buffer);

  const params = new URLSearchParams({
    client_id: CLIENT_ID,
    redirect_uri: REDIRECT_URI,
    response_type: "code",
    scope: "openid profile email",
    code_challenge: challenge,
    code_challenge_method: "S256",
    state,
    nonce,
  });

  return `${KEYCLOAK_URL}/realms/${REALM}/protocol/openid-connect/auth?${params}`;
}

/**
 * Exchanges the authorisation code returned by Keycloak for tokens.
 * Reads the code_verifier from sessionStorage automatically.
 */
export async function exchangeCodeForTokens(
  code: string
): Promise<TokenResponse> {
  const verifier = sessionStorage.getItem(VERIFIER_KEY);
  if (!verifier) throw new Error("PKCE verifier not found in sessionStorage");

  sessionStorage.removeItem(VERIFIER_KEY);

  const body = new URLSearchParams({
    grant_type: "authorization_code",
    client_id: CLIENT_ID,
    redirect_uri: REDIRECT_URI,
    code,
    code_verifier: verifier,
  });

  const response = await fetch(
    `${KEYCLOAK_URL}/realms/${REALM}/protocol/openid-connect/token`,
    {
      method: "POST",
      headers: { "Content-Type": "application/x-www-form-urlencoded" },
      body: body.toString(),
    }
  );

  if (!response.ok) {
    const error = await response.text();
    throw new Error(`Token exchange failed: ${error}`);
  }

  return response.json() as Promise<TokenResponse>;
}

/**
 * Stores tokens: sessionStorage for client-side access, cookie for
 * Next.js middleware and RSC (must be readable by server — not HttpOnly).
 */
export function storeTokens(tokens: TokenResponse): void {
  sessionStorage.setItem("access_token", tokens.access_token);
  sessionStorage.setItem("id_token", tokens.id_token);
  localStorage.setItem("refresh_token", tokens.refresh_token);

  const secure = window.location.protocol === "https:" ? "; Secure" : "";
  document.cookie = `access_token=${tokens.access_token}; path=/; SameSite=Lax; max-age=${tokens.expires_in}${secure}`;
}

/**
 * Retrieves the current access token from sessionStorage.
 */
export function getAccessToken(): string | null {
  return sessionStorage.getItem("access_token");
}

/**
 * Logs the user out by clearing tokens and redirecting to the Keycloak logout endpoint.
 */
export function logout(): void {
  const idToken = sessionStorage.getItem("id_token");
  sessionStorage.removeItem("access_token");
  sessionStorage.removeItem("id_token");
  localStorage.removeItem("refresh_token");
  document.cookie = "access_token=; path=/; max-age=0";

  const params = new URLSearchParams({
    client_id: CLIENT_ID,
    post_logout_redirect_uri: window.location.origin,
    ...(idToken ? { id_token_hint: idToken } : {}),
  });

  window.location.href = `${KEYCLOAK_URL}/realms/${REALM}/protocol/openid-connect/logout?${params}`;
}
