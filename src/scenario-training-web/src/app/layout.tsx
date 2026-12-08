import type { Metadata } from "next";
import Providers from "@/components/providers";
import "@xyflow/react/style.css";

export const metadata: Metadata = {
  title: "AI Scenario Training",
  description: "Role-aware AI scenario training platform",
};

export default function RootLayout({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="en">
      <body>
        <Providers>{children}</Providers>
      </body>
    </html>
  );
}
