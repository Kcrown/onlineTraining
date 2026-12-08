"use client";

import { type ReactNode, useEffect, useMemo, useState } from "react";
import { usePathname, useRouter } from "next/navigation";
import {
  AppBar,
  Box,
  Button,
  CircularProgress,
  Container,
  IconButton,
  Menu,
  MenuItem,
  Stack as MuiStack,
  Toolbar,
  Tooltip,
  Typography,
  type StackProps,
} from "@mui/material";
import LogoutOutlinedIcon from "@mui/icons-material/LogoutOutlined";
import LightModeOutlinedIcon from "@mui/icons-material/LightModeOutlined";
import DarkModeOutlinedIcon from "@mui/icons-material/DarkModeOutlined";
import SettingsBrightnessOutlinedIcon from "@mui/icons-material/SettingsBrightnessOutlined";
import {
  firstFrontendRoute,
  getIdentity,
  Identity,
  toFrontendRoute,
} from "@/lib/auth";
import { ThemePreference, useAppTheme, useToast } from "@/components/providers";

const navigation = [
  { legacy: "/", label: "Trainee" },
  { legacy: "/designer.html", label: "Designer" },
  { legacy: "/trainer.html", label: "Trainer" },
  { legacy: "/reports.html", label: "Reports" },
  { legacy: "/audit.html", label: "Audit" },
  { legacy: "/organization.html", label: "Organisation" },
];

function Stack({
  alignItems,
  sx,
  ...props
}: StackProps & { alignItems?: unknown }) {
  return (
    <MuiStack
      {...props}
      sx={{ alignItems, ...(sx as object) } as StackProps["sx"]}
    />
  );
}

export default function PortalShell({
  children,
}: {
  children: React.ReactNode;
}) {
  const router = useRouter();
  const pathname = usePathname();
  const [identity, setIdentity] = useState<Identity | null | undefined>(
    undefined,
  );
  const [appContext, setAppContext] = useState<{ organization: { name: string }; capabilities: { plan: string; aiScenarioGeneration: boolean; aiCustomerSimulation: boolean; monthlyAiGenerationLimit: number | null }; application: { version: string; releaseLabel: string } }>();
  const [themeAnchor, setThemeAnchor] = useState<HTMLElement | null>(null);
  const { preference, resolvedMode, setPreference } = useAppTheme();
  const { showToast } = useToast();
  useEffect(() => {
    getIdentity()
      .then(setIdentity)
      .catch(() => setIdentity(null));
  }, []);
  useEffect(() => {
    fetch("/api/app/context", { credentials: "include" })
      .then((response) => (response.ok ? response.json() : undefined))
      .then(setAppContext)
      .catch(() => undefined);
  }, []);
  const allowed = useMemo(
    () => identity?.destinations.map(toFrontendRoute) ?? [],
    [identity],
  );
  useEffect(() => {
    if (identity === null)
      router.replace(`/login?returnUrl=${encodeURIComponent(pathname)}`);
    else if (identity && !allowed.includes(pathname))
      router.replace(firstFrontendRoute(identity));
  }, [identity, allowed, pathname, router]);
  if (!identity || !allowed.includes(pathname))
    return (
      <Box sx={{ minHeight: "100vh", display: "grid", placeItems: "center" }}>
        <CircularProgress aria-label="Loading your portal" />
      </Box>
    );
  async function signOut() {
    await fetch("/api/auth/signout", {
      method: "POST",
      credentials: "include",
    });
    router.replace("/login");
  }
  const themeOptions: {
    value: ThemePreference;
    label: string;
    icon: ReactNode;
  }[] = [
    {
      value: "light",
      label: "Light",
      icon: <LightModeOutlinedIcon fontSize="small" />,
    },
    {
      value: "dark",
      label: "Dark",
      icon: <DarkModeOutlinedIcon fontSize="small" />,
    },
    {
      value: "system",
      label: "System",
      icon: <SettingsBrightnessOutlinedIcon fontSize="small" />,
    },
  ];
  const themeIcon =
    preference === "system" ? (
      <SettingsBrightnessOutlinedIcon />
    ) : resolvedMode === "dark" ? (
      <DarkModeOutlinedIcon />
    ) : (
      <LightModeOutlinedIcon />
    );
  return (
    <>
    <AppBar
      position="sticky"
      color="inherit"
      elevation={0}
      sx={{ borderBottom: 1, borderColor: "divider" }}
    >
      <Container maxWidth="xl">
        <Toolbar disableGutters sx={{ gap: 1, minHeight: 68 }}>
          <Typography
            variant="subtitle1"
            color="primary.main"
            sx={{ mr: 2, fontWeight: 850 }}
          >
            AI SCENARIO TRAINING
          </Typography>
          <Stack
            direction="row"
            spacing={0.25}
            sx={{ flexGrow: 1, overflowX: "auto" }}
          >
            {navigation
              .filter((item) => allowed.includes(toFrontendRoute(item.legacy)))
              .map((item) => (
                <Button
                  key={item.legacy}
                  color={
                    pathname === toFrontendRoute(item.legacy)
                      ? "primary"
                      : "inherit"
                  }
                  onClick={() => router.push(toFrontendRoute(item.legacy))}
                >
                  {item.label}
                </Button>
              ))}
          </Stack>
          <Tooltip title="Theme">
            <IconButton
              color="inherit"
              aria-label="Choose theme"
              aria-controls={themeAnchor ? "theme-menu" : undefined}
              aria-haspopup="true"
              onClick={(event) => setThemeAnchor(event.currentTarget)}
            >
              {themeIcon}
            </IconButton>
          </Tooltip>
          <Menu
            id="theme-menu"
            anchorEl={themeAnchor}
            open={Boolean(themeAnchor)}
            onClose={() => setThemeAnchor(null)}
          >
            {themeOptions.map((option) => (
              <MenuItem
                key={option.value}
                selected={preference === option.value}
                onClick={() => {
                  setPreference(option.value);
                  setThemeAnchor(null);
                  showToast(`${option.label} theme selected.`, "info");
                }}
              >
                <Stack direction="row" spacing={1} alignItems="center">
                  {option.icon}
                  <span>{option.label}</span>
                </Stack>
              </MenuItem>
            ))}
          </Menu>
          <Typography
            variant="body2"
            sx={{ display: { xs: "none", md: "block" }, mr: 1 }}
          >
            {identity.displayName} · {identity.organizationId}
          </Typography>
          <Button
            color="inherit"
            startIcon={<LogoutOutlinedIcon />}
            onClick={signOut}
          >
            Sign out
          </Button>
        </Toolbar>
      </Container>
    </AppBar>
    <Container maxWidth="xl" sx={{ py: 4 }}>
      {children}
    </Container>
    <Box component="footer" sx={{ borderTop: 1, borderColor: "divider", py: 2 }}>
      <Container maxWidth="xl">
        <Stack direction={{ xs: "column", md: "row" }} spacing={1} sx={{ justifyContent: "space-between" }}>
          <Typography variant="caption" color="text.secondary">{appContext ? `${appContext.organization.name} · Plan: ${appContext.capabilities.plan}` : identity.organizationId}</Typography>
          <Typography variant="caption" color="text.secondary">{appContext ? `AI Scenario Training Platform · Version ${appContext.application.version} · ${appContext.application.releaseLabel}` : "AI Scenario Training Platform"}</Typography>
          {appContext && <Typography variant="caption" color="text.secondary">AI: {appContext.capabilities.aiScenarioGeneration ? "Scenario generation" : "Manual design"} · {appContext.capabilities.aiCustomerSimulation ? "Customer simulation" : "Deterministic customer"} · {appContext.capabilities.monthlyAiGenerationLimit === null ? "Enterprise allowance" : `${appContext.capabilities.monthlyAiGenerationLimit} monthly generations`}</Typography>}
        </Stack>
      </Container>
    </Box>
    </>
  );
}
