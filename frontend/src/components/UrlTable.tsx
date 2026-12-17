import { UrlListItem } from "../types/api";

interface UrlTableProps {
  urls: UrlListItem[];
  onDelete: (alias: string) => void;
}

/* Tech Review - 
  - I reused the existing CSS class styles for this table
  - I added a confirmation dialog when deleting a record as it's generally good UX with destructive actions
  - I had to change the existing tests to support this

  _If I had more time_
  - It would be nice to use a component library for the confirmation dialog with better styling
  rather than using the default window.confirm.
*/
export const UrlTable = ({ urls, onDelete }: UrlTableProps) => {
  if (urls.length === 0)
    return <p className="empty-state">no shortened urls yet</p>;

  // Notes - It would be better to use a dialog modal component from a library for confirming the deletion, but this is sufficient for now
  const handleDelete = (alias: string) => {
    const confirmed = window.confirm(
      `Delete the short URL with alias: "${alias}"?\n\nThis can't be undone.`,
    );
    if (confirmed) onDelete(alias);
  };

  return (
    <div className="url-table-wrapper">
      <table className="url-table">
        <thead>
          <tr>
            <th>Full Url</th>
            <th>Short Url</th>
            <th>Alias</th>
            <th>Delete</th>
          </tr>
        </thead>
        <tbody>
          {urls.map((url) => (
            <tr key={url.alias}>
              <td>
                <a href={url.fullUrl} className="full-url">
                  {url.fullUrl}
                </a>
              </td>
              <td>
                <a href={url.shortUrl} className="short-url-link">
                  {url.shortUrl}
                </a>
              </td>
              <td>{url.alias}</td>
              <td className="actions-cell">
                <button
                  className="btn-danger"
                  onClick={() => handleDelete(url.alias)}
                  aria-label="Delete"
                >
                  Delete
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
};
