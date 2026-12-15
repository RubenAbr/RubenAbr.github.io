import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

// De proxy stuurt alles wat met /api begint door naar de ASP.NET-API.
// Zo draaien React en de API voor de browser op dezelfde origin
// en stuurt de browser de Identity-cookie gewoon mee.
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      "/api": {
        target: "https://localhost:7019",
        secure: false // lokaal ontwikkelcertificaat van dotnet
      }
    }
  }
});
