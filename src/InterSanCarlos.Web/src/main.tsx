import { createRoot } from 'react-dom/client'
import '@fontsource/raleway/400.css'
import '@fontsource/raleway/500.css'
import '@fontsource/raleway/600.css'
import '@fontsource/raleway/700.css'
import '@fontsource/raleway/800.css'
import { RouterProvider } from 'react-router-dom'
import { AppProviders } from '@/app/providers/AppProviders'
import { router } from '@/app/router/router'
import '@/design-system/tokens/theme.css'
import '@/styles/global.css'
import '@/styles/materials.css'
import '@/styles/shell.css'
import '@/styles/auth-glass.css'
import '@/styles/administration.css'

createRoot(document.getElementById('root')!).render(
  <AppProviders>
    <RouterProvider router={router} />
  </AppProviders>,
)
