export type Identity = { userId: string; displayName: string; organizationId: string; roles: string[]; destinations: string[] };
export type AuthConfig = { mode: string; localPasswordEnabled: boolean; externalProviderEnabled: boolean };

const routeMap: Record<string, string> = { "/": "/trainee", "/index.html": "/trainee", "/designer.html": "/designer", "/trainer.html": "/trainer", "/reports.html": "/reports", "/audit.html": "/audit", "/organization.html": "/organisation" };

export const toFrontendRoute = (destination: string) => routeMap[destination] ?? "/trainee";
export const firstFrontendRoute = (identity: Identity) => toFrontendRoute(identity.destinations[0] ?? "/");

export async function getAuthConfig(): Promise<AuthConfig> { const response = await fetch("/api/auth/config", { credentials: "include" }); if (!response.ok) throw new Error("Unable to load sign-in configuration."); return response.json(); }
export async function getIdentity(): Promise<Identity | null> { const response = await fetch("/api/auth/me", { credentials: "include" }); return response.ok ? response.json() : null; }
