import { afterEach, describe, expect, it } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import {
  createBrowserRouter,
  Link,
  Outlet,
  RouterProvider,
} from 'react-router-dom'

afterEach(() => {
  cleanup()
  window.history.replaceState(null, '', '/')
})

describe('browserRouter', () => {
  it('renders nested routes and performs same-origin navigation', async () => {
    window.history.replaceState(null, '', '/seguridad')
    const router = createBrowserRouter([
      {
        path: '/seguridad',
        element: (
          <main>
            <Outlet />
          </main>
        ),
        children: [
          {
            index: true,
            element: <Link to="/seguridad/mfa">Configurar MFA</Link>,
          },
          {
            path: 'mfa',
            element: <h1>MFA activa</h1>,
          },
        ],
      },
    ])

    render(<RouterProvider router={router} />)
    await userEvent.click(screen.getByRole('link', { name: 'Configurar MFA' }))

    expect(screen.getByRole('heading', { name: 'MFA activa' })).toBeVisible()
    expect(window.location.pathname).toBe('/seguridad/mfa')
  })

  it('rejects protocol-relative destinations', () => {
    const router = createBrowserRouter([
      {
        path: '/',
        element: <Link to="//malicious.example">Salir</Link>,
      },
    ])

    expect(() => render(<RouterProvider router={router} />)).toThrow(
      'La navegacion solo admite rutas internas seguras.',
    )
  })
})
