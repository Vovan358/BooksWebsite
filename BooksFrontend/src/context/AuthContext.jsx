import { useEffect, useState } from "react";

import { AuthContext } from "./useAuth";

function clearStoredAuth() {
  localStorage.removeItem("token");
  localStorage.removeItem("username");
}

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => localStorage.getItem("token") ? localStorage.getItem("username") : null);
  const [token, setToken] = useState(() => localStorage.getItem("token"));
  const [isAuthOpen, setAuthOpen] = useState(false);

  const openAuth = () => setAuthOpen(true);
  const closeAuth = () => setAuthOpen(false);


  useEffect(() => {
    const handleUnauthorized = () => {
      clearStoredAuth();
      setToken(null);
      setUser(null);
      setAuthOpen(false);
    };

    window.addEventListener("auth:unauthorized", handleUnauthorized);
    return () => window.removeEventListener("auth:unauthorized", handleUnauthorized);
  }, []);

  const login = async (newToken, username) => {
    localStorage.setItem("token", newToken);
    localStorage.setItem("username", username);

    setToken(newToken);
    setUser(username);

  };

  const logout = async () => {
    clearStoredAuth();
    setToken(null);
    setUser(null);
  };

  return (
    <AuthContext.Provider
      value={{ user, token, login, logout, openAuth, closeAuth, isAuthOpen }}
    >
      {children}
    </AuthContext.Provider>
  );
}
