import { useState, useCallback, useEffect } from "react";
import { api } from "../services/api";
import type { ShortenUrlResponse, UrlListItem } from "../types/api";
import { usePagination } from "./usePagination";

interface UseUrlShortenerReturn {
  urls: UrlListItem[];
  loading: boolean;
  error: string | null;
  lastCreated: ShortenUrlResponse | null;
  page: number;
  totalPages: number;
  totalCount: number;
  setPage: (page: number) => void;
  shorten: (fullUrl: string, customAlias?: string) => Promise<void>;
  deleteUrl: (alias: string) => Promise<void>;
  clearLastCreated: () => void;
}

// Notes - Set to small page size of 5 for testing
export const PAGE_SIZE = 5;

export function useUrlShortener(): UseUrlShortenerReturn {
  const [urls, setUrls] = useState<UrlListItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [lastCreated, setLastCreated] = useState<ShortenUrlResponse | null>(
    null,
  );
  const { page, setPage, pageSize, totalPages, totalCount, updateFromResult } =
    usePagination(PAGE_SIZE);

  const fetchPage = useCallback(
    async (pageToLoad: number) => {
      setLoading(true);
      setError(null);
      try {
        const data = await api.listPage(pageToLoad, pageSize);

        // The page no longer exists (e.g. the last item on the last page was deleted).
        // Step back to the new last page; the effect below will fetch it.
        if (
          data.items.length === 0 &&
          pageToLoad > 1 &&
          pageToLoad > data.totalPages
        ) {
          setPage(Math.max(1, data.totalPages));
          return;
        }

        setUrls(data.items);
        updateFromResult(data);
      } catch (e) {
        setError(e instanceof Error ? e.message : "Failed to load URLs.");
      } finally {
        setLoading(false);
      }
    },
    [pageSize, setPage, updateFromResult],
  );

  useEffect(() => {
    fetchPage(page);
  }, [page, fetchPage]);

  const shorten = useCallback(
    async (fullUrl: string, customAlias?: string) => {
      setError(null);
      setLastCreated(null);
      try {
        const result = await api.shorten({
          fullUrl,
          customAlias: customAlias || undefined,
        });
        setLastCreated(result);
        // Newest URLs are listed first, so show page 1 where the new one appears.
        // If already on page 1 the effect won't re-run, so fetch directly.
        if (page === 1) {
          await fetchPage(1);
        } else {
          setPage(1);
        }
      } catch (e) {
        setError(e instanceof Error ? e.message : "Failed to shorten URL.");
      }
    },
    [page, fetchPage],
  );

  const deleteUrl = useCallback(
    async (alias: string) => {
      setError(null);
      try {
        await api.delete(alias);
        // Re-fetch rather than filtering locally, so the gap is filled from the next
        // page and the totals stay correct.
        await fetchPage(page);
      } catch (e) {
        setError(e instanceof Error ? e.message : "Failed to delete URL.");
      }
    },
    [page, fetchPage],
  );

  const clearLastCreated = useCallback(() => setLastCreated(null), []);

  return {
    urls,
    loading,
    error,
    lastCreated,
    page,
    totalPages,
    totalCount,
    setPage,
    shorten,
    deleteUrl,
    clearLastCreated,
  };
}
