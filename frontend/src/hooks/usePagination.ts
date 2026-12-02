import { useState, useCallback } from "react";
import type { PagedResult } from "../types/api";

// Notes - Simple hook to extract pagination state out of the useUrlShortener.
// If we wanted to reuse this pagination in different places across the app,
// we could flesh it out more by handling the pagination logic too
export function usePagination(pageSize: number) {
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [totalCount, setTotalCount] = useState(0);

  // Copy the totals from an API response
  const updateFromResult = useCallback(<T>(result: PagedResult<T>) => {
    setTotalPages(result.totalPages);
    setTotalCount(result.totalCount);
  }, []);

  return { page, setPage, pageSize, totalPages, totalCount, updateFromResult };
}
