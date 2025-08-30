import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// Proxy /weather calls to .NET API
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      "/Weather": {
        target: "http://localhost:5190", // <-- CHANGE if your API runs on a different port
        changeOrigin: true,
      },
    },
  },
});
