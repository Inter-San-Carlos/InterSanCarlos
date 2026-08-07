/* oxlint-disable react/only-export-components */
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type AnchorHTMLAttributes,
  type MouseEvent,
  type ReactElement,
  type ReactNode,
} from 'react'

type NavigateOptions = {
  replace?: boolean
  state?: unknown
}

type BrowserLocation = {
  pathname: string
  search: string
  hash: string
  state: unknown
}

type RouteObject = {
  path?: string
  index?: boolean
  element: ReactElement
  children?: RouteObject[]
}

type BrowserRouter = {
  routes: RouteObject[]
}

type RouterContextValue = {
  location: BrowserLocation
  navigate: (to: string, options?: NavigateOptions) => void
}

const RouterContext = createContext<RouterContextValue | null>(null)
const OutletContext = createContext<ReactNode>(null)

export function createBrowserRouter(routes: RouteObject[]): BrowserRouter {
  return { routes }
}

export function RouterProvider({ router }: { router: BrowserRouter }) {
  const [location, setLocation] = useState(readLocation)

  useEffect(() => {
    const handlePopState = () => setLocation(readLocation())
    window.addEventListener('popstate', handlePopState)
    return () => window.removeEventListener('popstate', handlePopState)
  }, [])

  const navigate = useCallback((to: string, options: NavigateOptions = {}) => {
    const destination = normalizeInternalDestination(to)

    if (options.replace) {
      window.history.replaceState(options.state ?? null, '', destination)
    } else {
      window.history.pushState(options.state ?? null, '', destination)
    }

    setLocation(readLocation())
  }, [])

  const contextValue = useMemo(
    () => ({ location, navigate }),
    [location, navigate],
  )
  const routeElement = renderRoutes(router.routes, location.pathname, '')

  return (
    <RouterContext.Provider value={contextValue}>
      {routeElement ?? <Navigate to="/login" replace />}
    </RouterContext.Provider>
  )
}

export function Outlet() {
  return <>{useContext(OutletContext)}</>
}

export function Navigate({
  to,
  replace = false,
}: {
  to: string
  replace?: boolean
}) {
  const navigate = useNavigate()
  const location = useLocation()

  useEffect(() => {
    const destination = normalizeInternalDestination(to)
    const current = `${location.pathname}${location.search}${location.hash}`

    if (destination !== current) {
      navigate(destination, { replace })
    }
  }, [location.hash, location.pathname, location.search, navigate, replace, to])

  return null
}

export function useNavigate() {
  return useRequiredRouter().navigate
}

export function useLocation() {
  return useRequiredRouter().location
}

export function useSearchParams(): [
  URLSearchParams,
  (next: URLSearchParams | Record<string, string>) => void,
] {
  const location = useLocation()
  const navigate = useNavigate()
  const searchParams = useMemo(
    () => new URLSearchParams(location.search),
    [location.search],
  )
  const setSearchParams = useCallback(
    (next: URLSearchParams | Record<string, string>) => {
      const nextParams = next instanceof URLSearchParams
        ? next
        : new URLSearchParams(next)
      const search = nextParams.toString()
      navigate(`${location.pathname}${search ? `?${search}` : ''}`, {
        replace: true,
      })
    },
    [location.pathname, navigate],
  )

  return [searchParams, setSearchParams]
}

type LinkProps = Omit<AnchorHTMLAttributes<HTMLAnchorElement>, 'href'> & {
  to: string
}

export function Link({ to, onClick, target, ...props }: LinkProps) {
  const navigate = useNavigate()
  const destination = normalizeInternalDestination(to)

  function handleClick(event: MouseEvent<HTMLAnchorElement>) {
    onClick?.(event)

    if (event.defaultPrevented ||
        event.button !== 0 ||
        event.metaKey ||
        event.ctrlKey ||
        event.shiftKey ||
        event.altKey ||
        target === '_blank') {
      return
    }

    event.preventDefault()
    navigate(destination)
  }

  return <a {...props} href={destination} target={target} onClick={handleClick} />
}

type NavLinkProps = Omit<LinkProps, 'className'> & {
  end?: boolean
  className?: string | ((state: { isActive: boolean }) => string)
}

export function NavLink({ end = false, className, to, ...props }: NavLinkProps) {
  const { pathname } = useLocation()
  const destination = normalizeInternalDestination(to)
  const destinationPath = new URL(destination, window.location.origin).pathname
  const isActive = end
    ? pathname === destinationPath
    : pathname === destinationPath || pathname.startsWith(`${destinationPath}/`)
  const resolvedClassName = typeof className === 'function'
    ? className({ isActive })
    : className

  return <Link {...props} to={destination} className={resolvedClassName} />
}

function useRequiredRouter() {
  const context = useContext(RouterContext)

  if (!context) {
    throw new Error('El componente debe renderizarse dentro de RouterProvider.')
  }

  return context
}

function readLocation(): BrowserLocation {
  return {
    pathname: window.location.pathname,
    search: window.location.search,
    hash: window.location.hash,
    state: window.history.state,
  }
}

function normalizeInternalDestination(to: string) {
  if (!to.startsWith('/') || to.startsWith('//') || to.includes('\\')) {
    throw new Error('La navegacion solo admite rutas internas seguras.')
  }

  const destination = new URL(to, window.location.origin)

  if (destination.origin !== window.location.origin) {
    throw new Error('La navegacion entre origenes no esta permitida.')
  }

  return `${destination.pathname}${destination.search}${destination.hash}`
}

function renderRoutes(
  routes: RouteObject[],
  pathname: string,
  basePath: string,
): ReactNode | undefined {
  for (const route of routes) {
    if (route.index) {
      if (pathname === (basePath || '/')) {
        return route.element
      }

      continue
    }

    if (route.path === undefined) {
      const child = route.children
        ? renderRoutes(route.children, pathname, basePath)
        : undefined

      if (child !== undefined) {
        return withOutlet(route.element, child)
      }

      continue
    }

    const routePath = route.path.startsWith('/')
      ? route.path
      : joinPaths(basePath, route.path)
    const matchesSelf = pathname === routePath
    const matchesChild = route.children &&
      pathname.startsWith(`${routePath === '/' ? '' : routePath}/`)

    if (!matchesSelf && !matchesChild) {
      continue
    }

    if (route.children) {
      const child = renderRoutes(route.children, pathname, routePath)

      if (child !== undefined) {
        return withOutlet(route.element, child)
      }
    }

    if (matchesSelf) {
      return route.element
    }
  }

  return undefined
}

function withOutlet(element: ReactElement, outlet: ReactNode) {
  return (
    <OutletContext.Provider value={outlet}>
      {element}
    </OutletContext.Provider>
  )
}

function joinPaths(basePath: string, childPath: string) {
  return `${basePath === '/' ? '' : basePath}/${childPath}`.replace(/\/{2,}/g, '/')
}
