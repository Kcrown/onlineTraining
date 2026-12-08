"use client";

import { useEffect, useMemo, useState } from "react";
import { usePathname, useRouter } from "next/navigation";
import { AppBar, Box, Button, CircularProgress, Container, Stack, Toolbar, Typography } from "@mui/material";
import LogoutOutlinedIcon from "@mui/icons-material/LogoutOutlined";
import { firstFrontendRoute, getIdentity, Identity, toFrontendRoute } from "@/lib/auth";

const navigation = [
  { legacy: "/", label: "Trainee" }, { legacy: "/designer.html", label: "Designer" }, { legacy: "/trainer.html", label: "Trainer" },
  { legacy: "/reports.html", label: "Reports" }, { legacy: "/audit.html", label: "Audit" }, { legacy: "/organization.html", label: "Organisation" }
];

export default function PortalShell({ children }: { children: React.ReactNode }) {
  const router = useRouter(); const pathname = usePathname(); const [identity, setIdentity] = useState<Identity | null | undefined>(undefined);
  useEffect(() => { getIdentity().then(setIdentity).catch(() => setIdentity(null)); }, []);
  const allowed = useMemo(() => identity?.destinations.map(toFrontendRoute) ?? [], [identity]);
  useEffect(() => { if (identity === null) router.replace(`/login?returnUrl=${encodeURIComponent(pathname)}`); else if (identity && !allowed.includes(pathname)) router.replace(firstFrontendRoute(identity)); }, [identity, allowed, pathname, router]);
  if (!identity || !allowed.includes(pathname)) return <Box minHeight="100vh" display="grid" sx={{ placeItems: "center" }}><CircularProgress aria-label="Loading your portal" /></Box>;
  async function signOut() { await fetch("/api/auth/signout", { method: "POST", credentials: "include" }); router.replace("/login"); }
  return <><AppBar position="sticky" color="inherit" elevation={0} sx={{ borderBottom: 1, borderColor: "divider" }}><Container maxWidth="xl"><Toolbar disableGutters sx={{ gap: 1, minHeight: 68 }}><Typography variant="subtitle1" fontWeight={850} color="primary.main" sx={{ mr: 2 }}>AI SCENARIO TRAINING</Typography><Stack direction="row" spacing={.25} sx={{ flexGrow: 1, overflowX: "auto" }}>{navigation.filter(item => allowed.includes(toFrontendRoute(item.legacy))).map(item => <Button key={item.legacy} color={pathname === toFrontendRoute(item.legacy) ? "primary" : "inherit"} onClick={() => router.push(toFrontendRoute(item.legacy))}>{item.label}</Button>)}</Stack><Typography variant="body2" sx={{ display: { xs: "none", md: "block" }, mr: 1 }}>{identity.displayName} · {identity.organizationId}</Typography><Button color="inherit" startIcon={<LogoutOutlinedIcon />} onClick={signOut}>Sign out</Button></Toolbar></Container></AppBar><Container maxWidth="xl" sx={{ py: 4 }}>{children}</Container></>;
}
