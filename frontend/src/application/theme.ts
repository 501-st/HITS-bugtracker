import { createTheme } from '@mui/material/styles';

export const theme = createTheme({
  typography: { fontFamily: 'var(--font)' },
  palette: {
    primary: { main: '#3656d9' },
    error: { main: '#a8324a' },
    text: { primary: '#18264a', secondary: '#556582' },
    divider: '#dce4f2',
  },
  shape: { borderRadius: 8 },
  components: {
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: { root: { textTransform: 'none', letterSpacing: 0 } },
    },
    MuiOutlinedInput: {
      styleOverrides: { notchedOutline: { borderColor: '#cdd7e9' } },
    },
    MuiDialog: {
      styleOverrides: {
        paper: {
          border: '1px solid #dce4f2',
          borderRadius: 16,
          boxShadow: '0 14px 45px #15234138',
        },
        paperWidthMd: { maxWidth: 1064 },
      },
    },
    MuiBackdrop: {
      styleOverrides: {
        root: { backgroundColor: '#151f3773' },
        invisible: { backgroundColor: 'transparent' },
      },
    },
  },
});
