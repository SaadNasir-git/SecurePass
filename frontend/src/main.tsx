import { createRoot } from 'react-dom/client'
import { createBrowserRouter, RouterProvider } from 'react-router'
import './index.css'
import App from './App.tsx'
import Layout from './Layout.tsx'
import SignUp from './SignUp.tsx'
import LogIn from './Login.tsx'
import Dashboard from './Dashboard.tsx'
import DeletePasswords from './DeletePasswords.tsx'

const router = createBrowserRouter([
  {
    element: <Layout />,
    children: [
      { path: "/", element: <App /> },
      { path: "/signup", element: <SignUp /> },
      { path: "/login", element: <LogIn /> },
      { path: "/dashboard", element: <Dashboard /> },
      { path: "/delete-passwords", element: <DeletePasswords /> }
    ]
  }
])

createRoot(document.getElementById('root')!).render(
  <>
    <RouterProvider router={router} />
  </>
)
