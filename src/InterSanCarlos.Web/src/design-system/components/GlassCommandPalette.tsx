import { useEffect, useState } from 'react'
import { AppIcon, type AppIconName } from '@/design-system/primitives/AppIcon'
import { GlassModal } from '@/design-system/components/GlassModal'

export type CommandPaletteItem = {
  id: string
  label: string
  description: string
  icon: AppIconName
  keywords?: string[]
  onSelect: () => void
}

type GlassCommandPaletteProps = {
  open: boolean
  onClose: () => void
  items: CommandPaletteItem[]
}

export function GlassCommandPalette({
  open,
  onClose,
  items,
}: GlassCommandPaletteProps) {
  const [query, setQuery] = useState('')
  const [activeIndex, setActiveIndex] = useState(0)

  const normalizedQuery = query.trim().toLocaleLowerCase()
  const filteredItems = items.filter((item) =>
    [item.label, item.description, ...(item.keywords ?? [])]
      .join(' ')
      .toLocaleLowerCase()
      .includes(normalizedQuery),
  )

  useEffect(() => {
    if (open) {
      setQuery('')
      setActiveIndex(0)
    }
  }, [open])

  function selectItem(item: CommandPaletteItem | undefined) {
    if (!item) {
      return
    }

    onClose()
    item.onSelect()
  }

  return (
    <GlassModal
      open={open}
      onClose={onClose}
      title="Ir a una seccion"
      variant="dark"
      className="command-palette"
    >
      <div className="command-palette__search">
        <AppIcon name="search" />
        <label htmlFor="command-search" className="visually-hidden">
          Buscar seccion
        </label>
        <input
          id="command-search"
          data-autofocus
          type="search"
          placeholder="Buscar en la plataforma"
          autoComplete="off"
          value={query}
          onChange={(event) => {
            setQuery(event.target.value)
            setActiveIndex(0)
          }}
          onKeyDown={(event) => {
            if (event.key === 'ArrowDown') {
              event.preventDefault()
              setActiveIndex((current) =>
                filteredItems.length > 0
                  ? (current + 1) % filteredItems.length
                  : 0,
              )
            } else if (event.key === 'ArrowUp') {
              event.preventDefault()
              setActiveIndex((current) =>
                filteredItems.length > 0
                  ? (current - 1 + filteredItems.length) % filteredItems.length
                  : 0,
              )
            } else if (event.key === 'Enter') {
              event.preventDefault()
              selectItem(filteredItems[activeIndex])
            }
          }}
        />
        <kbd>Esc</kbd>
      </div>

      <div className="command-palette__results" role="listbox">
        {filteredItems.length > 0 ? (
          filteredItems.map((item, index) => (
            <button
              type="button"
              role="option"
              aria-selected={index === activeIndex}
              className={
                index === activeIndex
                  ? 'command-palette__result is-active'
                  : 'command-palette__result'
              }
              key={item.id}
              onMouseEnter={() => setActiveIndex(index)}
              onClick={() => selectItem(item)}
            >
              <AppIcon name={item.icon} />
              <span>
                <strong>{item.label}</strong>
                <small>{item.description}</small>
              </span>
            </button>
          ))
        ) : (
          <p className="command-palette__empty">No hay resultados.</p>
        )}
      </div>
    </GlassModal>
  )
}
