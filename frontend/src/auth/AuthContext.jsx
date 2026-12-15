import { createContext, useContext, useEffect, useState } from "react";
import * as authApi from "../api/auth.js";

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);

  // Vraag de API wie er is ingelogd (ook na een paginaverversing).
  async function refreshUser() {
    try {
      const current = await authApi.getMe();
      setUser(current);
    } catch {
      setUser(null); // 401: niemand ingelogd
    }
  }

  useEffect(() => {
    refreshUser();
  }, []);

  async function login(credentials) {
    await authApi.login(credentials);
    await refreshUser();
  }

  async function logout() {
    await authApi.logout();
    setUser(null);
  }

  // Alleen Editor en Admin zien beheerknoppen. De API controleert dit zelf ook.
  const canEdit = user?.roles.some(role => ["Editor", "Admin"].includes(role)) ?? false;

  return (
    <AuthContext.Provider value={{ user, canEdit, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  return useContext(AuthContext);
}
