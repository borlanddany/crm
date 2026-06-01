import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  output: "standalone",
  // Allow images from the API server
  images: {
    remotePatterns: [
      {
        protocol: "http",
        hostname: "localhost",
        port: "5000",
        pathname: "/**",
      },
    ],
  },
  // Proxy /api/graphql to the backend during development
  async rewrites() {
    return [
      {
        source: "/api/graphql",
        destination:
          process.env.GRAPHQL_API_URL ?? "http://localhost:5000/graphql",
      },
    ];
  },
};

export default nextConfig;
