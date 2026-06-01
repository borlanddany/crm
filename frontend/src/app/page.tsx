import { redirect } from "next/navigation";

/**
 * Root page: immediately redirect to /clients.
 * This is a Server Component so the redirect happens before any HTML is sent.
 */
export default function HomePage() {
  redirect("/clients");
}
