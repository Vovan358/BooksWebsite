import { useEffect, useMemo, useRef } from "react";

function Pagination({
  page,
  totalPages,
  onPageChange,
  totalItems = 0,
  pageSize = 0,
}) {
  const wrapRef = useRef(null);
  const lastPageRef = useRef(page);
  const safeTotalPages = Math.max(totalPages || 1, 1);
  const safePage = Math.min(Math.max(page || 1, 1), safeTotalPages);
  const visibleStart = totalItems === 0 ? 0 : (safePage - 1) * pageSize + 1;
  const visibleEnd =
    totalItems === 0 ? 0 : Math.min(safePage * pageSize, totalItems);

  const pages = useMemo(() => {
    const start = Math.max(1, safePage - 2);
    const end = Math.min(safeTotalPages, safePage + 2);

    return Array.from(
      { length: end - start + 1 },
      (_, index) => start + index
    );
  }, [safePage, safeTotalPages]);

  useEffect(() => {
    if (lastPageRef.current === safePage) return;
    lastPageRef.current = safePage;

    const scrollToPagination = () => {
      wrapRef.current?.scrollIntoView({
        behavior: "smooth",
        block: "center",
      });
    };

    window.setTimeout(scrollToPagination, 0);
    window.setTimeout(scrollToPagination, 180);
  }, [safePage]);

  const changePage = (nextPage) => {
    if (nextPage === safePage) return;
    onPageChange(nextPage);
  };

  return (
    <div className="pagination-wrap" ref={wrapRef}>
      <div className="pagination">
        <button
          className="pagination-button"
          onClick={() => changePage(1)}
          disabled={safePage <= 1}
          type="button"
        >
          {"<<"}
        </button>
        <button
          className="pagination-button"
          onClick={() => changePage(safePage - 1)}
          disabled={safePage <= 1}
          type="button"
        >
          {"<"}
        </button>
        {pages.map((item) => (
          <button
            className={`pagination-button ${item === safePage ? "is-active" : ""}`}
            key={item}
            onClick={() => changePage(item)}
            type="button"
          >
            {item}
          </button>
        ))}
        <button
          className="pagination-button"
          onClick={() => changePage(safePage + 1)}
          disabled={safePage >= safeTotalPages}
          type="button"
        >
          {">"}
        </button>
        <button
          className="pagination-button"
          onClick={() => changePage(safeTotalPages)}
          disabled={safePage >= safeTotalPages}
          type="button"
        >
          {">>"}
        </button>
      </div>
      {pageSize > 0 && (
        <div className="pagination-summary">
          {visibleStart}-{visibleEnd} из {totalItems}
        </div>
      )}
    </div>
  );
}

export default Pagination;
