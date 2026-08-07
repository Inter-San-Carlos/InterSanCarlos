import { AppIcon } from '@/design-system/primitives/AppIcon'

type PaginationProps = {
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  onPageChange: (page: number) => void
  onPageSizeChange?: (pageSize: number) => void
}

export function Pagination({
  page,
  pageSize,
  totalCount,
  totalPages,
  onPageChange,
  onPageSizeChange,
}: PaginationProps) {
  const firstResult = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const lastResult = Math.min(page * pageSize, totalCount)

  return (
    <div className="data-pagination" aria-label="Paginacion">
      <p>
        {firstResult}-{lastResult} de {totalCount}
      </p>

      <div className="data-pagination__actions">
        {onPageSizeChange ? (
          <label>
            <span className="visually-hidden">Resultados por pagina</span>
            <select
              value={pageSize}
              onChange={(event) => onPageSizeChange(Number(event.target.value))}
              aria-label="Resultados por pagina"
            >
              <option value="10">10 por pagina</option>
              <option value="25">25 por pagina</option>
              <option value="50">50 por pagina</option>
            </select>
          </label>
        ) : null}

        <button
          type="button"
          className="icon-button"
          onClick={() => onPageChange(page - 1)}
          disabled={page <= 1}
          aria-label="Pagina anterior"
        >
          <AppIcon name="chevron-left" />
        </button>
        <span>
          Pagina {page} de {Math.max(totalPages, 1)}
        </span>
        <button
          type="button"
          className="icon-button"
          onClick={() => onPageChange(page + 1)}
          disabled={page >= totalPages}
          aria-label="Pagina siguiente"
        >
          <AppIcon name="chevron-left" className="is-reversed" />
        </button>
      </div>
    </div>
  )
}
