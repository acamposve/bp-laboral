import { useCallback, useState } from "react";

import { ApiError } from "../api/session";
import { mutationMessage } from "../api/commands";

export type MutationRunner = {
  pending: boolean;
  error: string | null;
  success: string | null;
  run: <T>(action: () => Promise<T>, successMessage: string) => Promise<T | null>;
  reset: () => void;
};

/**
 * Shared state for an authorized mutation: the pending flag disables the control so a double
 * submit cannot fire two writes, and every failure is reduced to a Spanish message derived from
 * the sanitized status code — never from server exception text.
 */
export function useMutation(): MutationRunner {
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const reset = useCallback(() => {
    setError(null);
    setSuccess(null);
  }, []);

  const run = useCallback(
    async <T,>(action: () => Promise<T>, successMessage: string): Promise<T | null> => {
      setPending(true);
      setError(null);
      setSuccess(null);
      try {
        const result = await action();
        setSuccess(successMessage);
        return result;
      } catch (cause) {
        setError(
          cause instanceof ApiError
            ? cause.message
            : mutationMessage(0),
        );
        return null;
      } finally {
        setPending(false);
      }
    },
    [],
  );

  return { pending, error, success, run, reset };
}
