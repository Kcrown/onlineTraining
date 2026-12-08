import { createTheme } from "@mui/material/styles";

const theme = createTheme({
  palette: { primary: { main: "#126d58" }, secondary: { main: "#315473" }, background: { default: "#edf4f7", paper: "#ffffff" } },
  shape: { borderRadius: 10 },
  typography: { fontFamily: "Aptos, Segoe UI, Arial, sans-serif", h4: { fontWeight: 750 }, button: { fontWeight: 750, textTransform: "none" } }
});

export default theme;
