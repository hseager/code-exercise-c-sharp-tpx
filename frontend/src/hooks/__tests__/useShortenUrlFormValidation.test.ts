import { act } from "react";
import { renderHook } from "@testing-library/react";
import { describe, it, expect } from "vitest";
import { useShortenUrlFormValidation } from "../useShortenUrlFormValidation";

const validateWith = (fullUrl: string, alias = "") => {
  const { result } = renderHook(() => useShortenUrlFormValidation());
  let isValid!: boolean;
  act(() => {
    isValid = result.current.validate(fullUrl, alias);
  });
  return { isValid, error: result.current.validationError };
};

describe("useShortenUrlFormValidation", () => {
  it.each([
    ["", "required"],
    ["   ", "required"],
    ["not-a-url", "valid URL"],
    ["ftp://example.com", "valid URL"],
    ["javascript:alert(1)", "valid URL"],
  ])("rejects URL %j", (url, message) => {
    const { isValid, error } = validateWith(url);
    expect(isValid).toBe(false);
    expect(error).toMatch(new RegExp(message, "i"));
  });

  it.each(["a", "a".repeat(65), "my alias", "my_alias", "héllo"])(
    "rejects alias %j",
    (alias) => {
      const { isValid, error } = validateWith("https://example.com", alias);
      expect(isValid).toBe(false);
      expect(error).toMatch(/letters, numbers, and hyphens/i);
    },
  );

  it.each(["", "   ", "ab", "a".repeat(64), "My-Alias-1"])(
    "accepts alias %j",
    (alias) => {
      expect(validateWith("https://example.com", alias)).toEqual({
        isValid: true,
        error: null,
      });
    },
  );

  it("accepts http as well as https", () => {
    expect(validateWith("http://example.com").isValid).toBe(true);
  });

  it("resetValidationErrors clears the error", () => {
    const { result } = renderHook(() => useShortenUrlFormValidation());
    act(() => {
      result.current.validate("", "");
    });
    act(() => result.current.resetValidationErrors());
    expect(result.current.validationError).toBeNull();
  });
});
