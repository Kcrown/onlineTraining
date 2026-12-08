import { createTheme, type PaletteMode } from "@mui/material/styles";

export function createAppTheme(mode: PaletteMode) {
  const dark = mode === "dark";
  return createTheme({
    palette: {
      mode,
      primary: { main: dark ? "#56b89c" : "#126d58" },
      secondary: { main: dark ? "#9fc4e6" : "#315473" },
      background: { default: dark ? "#101817" : "#edf4f7", paper: dark ? "#182321" : "#ffffff" },
      divider: dark ? "rgba(220, 240, 234, .16)" : "rgba(17, 51, 68, .14)"
    },
    shape: { borderRadius: 10 },
    typography: {
      fontFamily: "ui-sans-serif, -apple-system, BlinkMacSystemFont, 'Segoe UI Variable', 'Segoe UI', Inter, Arial, sans-serif",
      fontWeightRegular: 400,
      fontWeightMedium: 500,
      fontWeightBold: 650,
      h4: { fontWeight: 650, letterSpacing: "-0.035em" },
      h5: { fontWeight: 650, letterSpacing: "-0.025em" },
      h6: { fontWeight: 600, letterSpacing: "-0.015em" },
      subtitle1: { fontWeight: 600 },
      button: { fontWeight: 600, textTransform: "none", letterSpacing: "0" }
    },
    components: {
      MuiAppBar: { styleOverrides: { root: { backgroundImage: "none" } } },
      MuiCard: { styleOverrides: { root: { backgroundImage: "none" } } },
      MuiChip: { defaultProps: { variant: "outlined" } }
    }
  });
}
