import { renderHook, act, waitFor } from "@testing-library/react";
import { describe, it, expect, vi, beforeEach } from "vitest";
import { useUrlShortener, PAGE_SIZE } from "../useUrlShortener";
import { api } from "../../services/api";
import type { PagedResult, UrlListItem } from "../../types/api";

vi.mock("../../services/api", () => ({
  api: {
    listPage: vi.fn(),
    shorten: vi.fn(),
    delete: vi.fn(),
  },
}));

const mockedApi = vi.mocked(api);

const item = (alias: string): UrlListItem => ({
  alias,
  fullUrl: `https://example.com/${alias}`,
  shortUrl: `http://localhost/${alias}`,
});

const pageOf = (
  page: number,
  aliases: string[],
  totalCount: number,
): PagedResult<UrlListItem> => ({
  items: aliases.map(item),
  page,
  pageSize: PAGE_SIZE,
  totalCount,
  totalPages: Math.ceil(totalCount / PAGE_SIZE),
});

describe("useUrlShortener paging", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("loads page 1 on mount", async () => {
    mockedApi.listPage.mockResolvedValue(pageOf(1, ["a", "b"], 12));

    const { result } = renderHook(() => useUrlShortener());

    await waitFor(() => expect(result.current.urls).toHaveLength(2));
    expect(mockedApi.listPage).toHaveBeenCalledWith(1, PAGE_SIZE);
    expect(result.current.page).toBe(1);
    expect(result.current.totalPages).toBe(3);
    expect(result.current.totalCount).toBe(12);
  });

  it("fetches the new page when setPage is called", async () => {
    mockedApi.listPage
      .mockResolvedValueOnce(pageOf(1, ["a"], 12))
      .mockResolvedValueOnce(pageOf(2, ["k", "l"], 12));

    const { result } = renderHook(() => useUrlShortener());
    await waitFor(() => expect(result.current.urls).toHaveLength(1));

    act(() => result.current.setPage(2));

    await waitFor(() =>
      expect(result.current.urls.map((u) => u.alias)).toEqual(["k", "l"]),
    );
    expect(mockedApi.listPage).toHaveBeenLastCalledWith(2, PAGE_SIZE);
  });

  it("returns to page 1 after shortening a URL", async () => {
    mockedApi.listPage
      .mockResolvedValueOnce(pageOf(1, ["a"], 12))
      .mockResolvedValueOnce(pageOf(2, ["k"], 12))
      .mockResolvedValueOnce(pageOf(1, ["new", "a"], 13));
    mockedApi.shorten.mockResolvedValue(item("new"));

    const { result } = renderHook(() => useUrlShortener());
    await waitFor(() => expect(result.current.urls).toHaveLength(1));
    act(() => result.current.setPage(2));
    await waitFor(() => expect(result.current.urls[0].alias).toBe("k"));

    await act(() => result.current.shorten("https://example.com/new"));

    await waitFor(() => expect(result.current.page).toBe(1));
    await waitFor(() => expect(result.current.urls[0].alias).toBe("new"));
  });

  it("re-fetches the current page after deleting", async () => {
    mockedApi.listPage
      .mockResolvedValueOnce(pageOf(1, ["a", "b"], 2))
      .mockResolvedValueOnce(pageOf(1, ["b"], 1));
    mockedApi.delete.mockResolvedValue(undefined);

    const { result } = renderHook(() => useUrlShortener());
    await waitFor(() => expect(result.current.urls).toHaveLength(2));

    await act(() => result.current.deleteUrl("a"));

    expect(mockedApi.listPage).toHaveBeenCalledTimes(2);
    expect(result.current.urls.map((u) => u.alias)).toEqual(["b"]);
    expect(result.current.totalCount).toBe(1);
  });

  it("steps back a page when deleting the last item on the last page", async () => {
    mockedApi.listPage
      .mockResolvedValueOnce(pageOf(1, ["a"], PAGE_SIZE + 1)) // mount: 2 pages
      .mockResolvedValueOnce(pageOf(2, ["k"], PAGE_SIZE + 1)) // go to page 2 (1 item)
      .mockResolvedValueOnce(pageOf(2, [], PAGE_SIZE)) // after delete: only 1 page left
      .mockResolvedValueOnce(pageOf(1, ["a"], PAGE_SIZE)); // stepped back to page 1
    mockedApi.delete.mockResolvedValue(undefined);

    const { result } = renderHook(() => useUrlShortener());
    await waitFor(() => expect(result.current.urls).toHaveLength(1));
    act(() => result.current.setPage(2));
    await waitFor(() => expect(result.current.urls[0].alias).toBe("k"));

    await act(() => result.current.deleteUrl("k"));

    await waitFor(() => expect(result.current.page).toBe(1));
    await waitFor(() => expect(result.current.urls[0].alias).toBe("a"));
    expect(result.current.totalPages).toBe(1);
  });
});
