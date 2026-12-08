"use client";

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";
import { AppRouterCacheProvider } from "@mui/material-nextjs/v16-appRouter";
import { Alert, Snackbar } from "@mui/material";
import CssBaseline from "@mui/material/CssBaseline";
import { ThemeProvider, type PaletteMode } from "@mui/material/styles";
import { createAppTheme } from "@/theme";

export type ThemePreference = "light" | "dark" | "system";
type AppThemeContextValue = {
  preference: ThemePreference;
  resolvedMode: PaletteMode;
  setPreference: (preference: ThemePreference) => void;
};
const AppThemeContext = createContext<AppThemeContextValue | undefined>(
  undefined,
);
type ToastSeverity = "success" | "error" | "info" | "warning";
type ToastContextValue = {
  showToast: (message: string, severity?: ToastSeverity) => void;
};
const ToastContext = createContext<ToastContextValue | undefined>(undefined);
const storageKey = "ai-scenario-training-theme";

export function useAppTheme() {
  const value = useContext(AppThemeContext);
  if (!value) throw new Error("useAppTheme must be used within Providers.");
  return value;
}

export function useToast() {
  const value = useContext(ToastContext);
  if (!value) throw new Error("useToast must be used within Providers.");
  return value;
}

export default function Providers({ children }: { children: React.ReactNode }) {
  const [preference, setPreferenceState] = useState<ThemePreference>("system");
  const [systemMode, setSystemMode] = useState<PaletteMode>("light");
  const [toast, setToast] = useState<{
    message: string;
    severity: ToastSeverity;
  }>();
  useEffect(() => {
    const media = window.matchMedia("(prefers-color-scheme: dark)");
    const updateSystemMode = () =>
      setSystemMode(media.matches ? "dark" : "light");
    const saved = window.localStorage.getItem(storageKey);
    if (saved === "light" || saved === "dark" || saved === "system")
      setPreferenceState(saved);
    updateSystemMode();
    media.addEventListener("change", updateSystemMode);
    return () => media.removeEventListener("change", updateSystemMode);
  }, []);
  const resolvedMode: PaletteMode =
    preference === "system" ? systemMode : preference;
  const theme = useMemo(() => createAppTheme(resolvedMode), [resolvedMode]);
  const setPreference = (next: ThemePreference) => {
    setPreferenceState(next);
    window.localStorage.setItem(storageKey, next);
  };
  const showToast = useCallback(
    (message: string, severity: ToastSeverity = "success") =>
      setToast({ message, severity }),
    [],
  );
  return (
    <AppRouterCacheProvider options={{ enableCssLayer: true }}>
      <ToastContext.Provider value={{ showToast }}>
        <AppThemeContext.Provider
          value={{ preference, resolvedMode, setPreference }}
        >
          <ThemeProvider theme={theme}>
            <CssBaseline />
            {children}
            <Snackbar
              open={Boolean(toast)}
              autoHideDuration={5000}
              anchorOrigin={{ vertical: "bottom", horizontal: "center" }}
              onClose={(_, reason) => {
                if (reason !== "clickaway") setToast(undefined);
              }}
            >
              <Alert
                severity={toast?.severity}
                variant="filled"
                onClose={() => setToast(undefined)}
                sx={{ width: "100%" }}
              >
                {toast?.message}
              </Alert>
            </Snackbar>
          </ThemeProvider>
        </AppThemeContext.Provider>
      </ToastContext.Provider>
    </AppRouterCacheProvider>
  );
}
