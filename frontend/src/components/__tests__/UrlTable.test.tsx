import { render, screen, fireEvent } from "@testing-library/react";
import { describe, it, expect, vi } from "vitest";
import { UrlTable } from "../UrlTable";
import type { UrlListItem } from "../../types/api";

const mockUrls: UrlListItem[] = [
  {
    alias: "abc",
    fullUrl: "https://example.com",
    shortUrl: "http://localhost:8080/abc",
  },
  {
    alias: "def",
    fullUrl: "https://another.com/path",
    shortUrl: "http://localhost:8080/def",
  },
];

describe("UrlTable", () => {
  it("shows empty state when there are no URLs", () => {
    render(<UrlTable urls={[]} onDelete={vi.fn()} />);
    expect(screen.getByText(/no shortened urls yet/i)).toBeInTheDocument();
  });

  it("renders a row for each URL", () => {
    render(<UrlTable urls={mockUrls} onDelete={vi.fn()} />);
    expect(screen.getByText("http://localhost:8080/abc")).toBeInTheDocument();
    expect(screen.getByText("http://localhost:8080/def")).toBeInTheDocument();
  });

  it("calls onDelete when the user confirms", () => {
    vi.spyOn(window, "confirm").mockReturnValue(true);
    const onDelete = vi.fn();
    render(<UrlTable urls={mockUrls} onDelete={onDelete} />);

    fireEvent.click(screen.getAllByRole("button", { name: /delete/i })[0]);

    expect(window.confirm).toHaveBeenCalledWith(expect.stringContaining("abc"));
    expect(onDelete).toHaveBeenCalledWith("abc");
  });

  it("does not call onDelete when the user cancels", () => {
    vi.spyOn(window, "confirm").mockReturnValue(false);
    const onDelete = vi.fn();
    render(<UrlTable urls={mockUrls} onDelete={onDelete} />);

    fireEvent.click(screen.getAllByRole("button", { name: /delete/i })[0]);

    expect(onDelete).not.toHaveBeenCalled();
  });
});
