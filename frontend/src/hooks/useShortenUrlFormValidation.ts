import { useState } from "react";

interface UseFormValidationReturn {
  validationError: string | null;
  resetValidationErrors: () => void;
  validate: (fullUrl: string, customAlias: string) => boolean;
}

// Notes - Instead of duplicating the alias validation between frontend & backend, we could expose an endpoint from the controller to validate the alias before submitting the form.
const ALIAS_PATTERN = /^[a-zA-Z0-9-]{2,64}$/;

/* Tech Review -  
  - I moved the form validation into its own hook to separate concerns and so that it's easier to write tests for
  
  _If I had more time_
    - Ideally the alias validation logic wouldn't be duplicated between the backend & frontend, and 
    could be handled only on the serverside
    - This logic could get out of sync if the requirements change over time
    - Although balancing between client side and server side validation can be tricky
    - We could use a validation library like zod
*/
export const useShortenUrlFormValidation = (): UseFormValidationReturn => {
  const [validationError, setValidationError] = useState<string | null>(null);

  const resetValidationErrors = () => setValidationError(null);

  function isValidHttpUrl(value: string): boolean {
    try {
      const { protocol } = new URL(value);
      return protocol === "http:" || protocol === "https:";
    } catch {
      return false;
    }
  }

  const validate = (fullUrl: string, customAlias: string) => {
    const url = fullUrl.trim();
    if (!url) {
      setValidationError("URL is required.");
      return false;
    }

    if (!isValidHttpUrl(url)) {
      setValidationError(
        "Please enter a valid URL (starting with http:// or https://).",
      );
      return false;
    }

    const alias = customAlias.trim();
    if (alias && !ALIAS_PATTERN.test(alias)) {
      setValidationError(
        "Alias may only contain letters, numbers, and hyphens (2–64 characters).",
      );
      return false;
    }

    resetValidationErrors();
    return true;
  };

  return { validationError, resetValidationErrors, validate };
};
