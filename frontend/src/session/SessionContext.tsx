import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import type { ReactNode } from "react";

import { ApiError, fetchSession, signOut as apiSignOut } from "../api/session";
import type { ApiSession } from "../api/session";
import { PastelThemeProvider } from "../theme/PastelThemeProvider";

type SessionState = {
  session: ApiSession | null;
  loading: boolean;
  error: string | null;
  refresh: () => Promise<void>;
  signOut: () => Promise<void>;
};

const SessionContext = createContext<SessionState | null>(null);

export function SessionProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<ApiSession | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const refresh = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setSession(await fetchSession());
    } catch (cause) {
      setSession(null);
      setError(cause instanceof ApiError ? cause.message : "No se pudo consultar la sesión.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    // Defer the first load so the effect does not synchronously set state.
    void Promise.resolve().then(refresh);
  }, [refresh]);

  const signOut = useCallback(async () => {
    await apiSignOut();
    setSession(null);
  }, []);

  const value = useMemo(
    () => ({ session, loading, error, refresh, signOut }),
    [session, loading, error, refresh, signOut],
  );

  return (
    <PastelThemeProvider>
      <SessionContext.Provider value={value}>{children}</SessionContext.Provider>
    </PastelThemeProvider>
  );
}

export function useSession(): SessionState {
  const context = useContext(SessionContext);
  if (!context) throw new Error("useSession must be used inside SessionProvider");
  return context;
}
