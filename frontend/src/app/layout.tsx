import type { Metadata } from "next";
import { ApolloWrapper } from "@/components/ApolloWrapper";
import "./globals.css";

export const metadata: Metadata = {
  title: "CRM Platform",
  description: "Customer Relationship Management",
};

export default function RootLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <html lang="en">
      <body>
        <ApolloWrapper>{children}</ApolloWrapper>
      </body>
    </html>
  );
}
