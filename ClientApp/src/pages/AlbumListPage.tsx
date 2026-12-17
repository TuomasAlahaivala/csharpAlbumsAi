import { useEffect, useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { getAlbumSuggestions, getAlbums } from "../api";
import { StatusMessage } from "../components/StatusMessage";
import type { AlbumListResponse, AlbumSuggestion } from "../types";

export function AlbumListPage() {
  const [params, setParams] = useSearchParams();
  const search = params.get("search") ?? "";
  const format = params.get("format") ?? "";
  const [searchInput, setSearchInput] = useState(search);
  const [formatInput, setFormatInput] = useState(format);
  const [result, setResult] = useState<AlbumListResponse>();
  const [error, setError] = useState("");
  const [suggestions, setSuggestions] = useState<AlbumSuggestion[]>();
  const [suggestionError, setSuggestionError] = useState("");
  const [suggestionsLoading, setSuggestionsLoading] = useState(false);
  const [suggestionRetry, setSuggestionRetry] = useState(0);
  const [loadedFilterKey, setLoadedFilterKey] = useState("");
  const filterKey = `${search}\0${format}`;

  useEffect(() => {
    setSearchInput(search);
    setFormatInput(format);
    const controller = new AbortController();
    setLoadedFilterKey("");
    setError("");
    setSuggestions(undefined);
    setSuggestionError("");
    setSuggestionsLoading(false);

    getAlbums(search, format, controller.signal)
      .then((albums) => {
        if (controller.signal.aborted) return;
        setResult(albums);
        setLoadedFilterKey(filterKey);
      })
      .catch((reason: unknown) => {
        if (controller.signal.aborted) return;
        setError(reason instanceof Error ? reason.message : "Could not load albums.");
      });

    return () => controller.abort();
  }, [search, format, filterKey]);

  useEffect(() => {
    if (!result || loadedFilterKey !== filterKey) return;
    if (result.albums.length === 0) {
      setSuggestions([]);
      setSuggestionsLoading(false);
      return;
    }

    const controller = new AbortController();
    setSuggestions(undefined);
    setSuggestionError("");
    setSuggestionsLoading(true);

    getAlbumSuggestions(search, format, controller.signal)
      .then(setSuggestions)
      .catch((reason: unknown) => {
        if (controller.signal.aborted) return;
        setSuggestionError(reason instanceof Error ? reason.message : "Could not load album suggestions.");
      })
      .finally(() => {
        if (!controller.signal.aborted) setSuggestionsLoading(false);
      });

    return () => controller.abort();
  }, [search, format, filterKey, loadedFilterKey, result, suggestionRetry]);

  const applyFilters = (event: FormEvent) => {
    event.preventDefault();
    const next = new URLSearchParams();
    if (searchInput.trim()) next.set("search", searchInput.trim());
    if (formatInput) next.set("format", formatInput);
    setParams(next);
  };

  return (
    <>
      <section className="toolbar">
        <div>
          <h1>My Albums</h1>
          <p>{result ? `${result.albums.length} album${result.albums.length === 1 ? "" : "s"} in this view` : "Loading albums…"}</p>
        </div>
        <Link className="button primary" to="/Albums/Create">Add album</Link>
      </section>
      <form className="filters" onSubmit={applyFilters}>
        <label>
          <span>Search</span>
          <input type="search" value={searchInput} onChange={(e) => setSearchInput(e.target.value)} placeholder="Title, artist, or genre" />
        </label>
        <label>
          <span>Format</span>
          <select value={formatInput} onChange={(e) => setFormatInput(e.target.value)}>
            <option value="">All formats</option>
            {result?.availableFormats.map((value) => <option key={value}>{value}</option>)}
          </select>
        </label>
        <button className="button" type="submit">Filter</button>
      </form>
      {error && <StatusMessage message={error} />}
      {!error && !result && <div className="empty-state" aria-live="polite">Loading albums…</div>}
      {result?.albums.length === 0 && (
        <div className="empty-state">
          <h2>No albums found</h2>
          <p>Add a record you own or adjust the current filters.</p>
          <Link className="button primary" to="/Albums/Create">Add album</Link>
        </div>
      )}
      {result && result.albums.length > 0 && (
        <div className="album-grid">
          {result.albums.map((album) => (
            <article className="album-card" key={album.id}>
              <div className="album-card__header">
                <div><h2>{album.title}</h2><p>{album.artist}</p></div>
                {album.isFavorite && <span className="favorite" title="Favorite">Star</span>}
              </div>
              <dl>
                <div><dt>Year</dt><dd>{album.releaseYear}</dd></div>
                <div><dt>Format</dt><dd>{album.format}</dd></div>
                <div><dt>Genre</dt><dd>{album.genre}</dd></div>
                <div><dt>Condition</dt><dd>{album.condition}</dd></div>
              </dl>
              {album.notes && <p className="notes">{album.notes}</p>}
              <div className="card-actions">
                <Link className="button" to={`/Albums/Edit/${album.id}`}>Edit</Link>
                <Link className="button danger" to={`/Albums/Delete/${album.id}`}>Delete</Link>
              </div>
            </article>
          ))}
        </div>
      )}
      {result && (
        <section className="suggestions" aria-labelledby="suggestions-heading">
          <h2 id="suggestions-heading">Album suggestions</h2>
          <p>Recommendations based on albums matching your current filters.</p>
          {suggestionsLoading && <div className="empty-state" aria-live="polite">Finding albums you might enjoy…</div>}
          {suggestionError && (
            <>
              <StatusMessage message={suggestionError} />
              <button className="button" type="button" onClick={() => setSuggestionRetry((value) => value + 1)}>
                Retry suggestions
              </button>
            </>
          )}
          {!suggestionsLoading && !suggestionError && suggestions?.length === 0 && (
            <p>{result.albums.length === 0 ? "Add albums matching these filters to get suggestions." : "No suggestions are available for this collection yet."}</p>
          )}
          {!suggestionError && suggestions && suggestions.length > 0 && (
            <div className="album-grid suggestions__grid">
              {suggestions.map((suggestion) => (
                <article className="album-card" key={`${suggestion.artist}-${suggestion.title}`}>
                  <div className="album-card__header">
                    <div><h3>{suggestion.title}</h3><p>{suggestion.artist}</p></div>
                  </div>
                  <p className="notes">{suggestion.reason}</p>
                </article>
              ))}
            </div>
          )}
        </section>
      )}
    </>
  );
}
