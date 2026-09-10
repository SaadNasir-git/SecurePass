import { Outlet } from 'react-router'
import Navbar from './components/Navbar'
import { Toaster } from 'sonner'
import { ConfirmContainer } from 'react-confirm-lite'

const Layout = () => {
    return (
        <>
            <ConfirmContainer defaultColorSchema='light'/>
            <Navbar />
            <Outlet />
            <Toaster />
        </>
    )
}

export default Layout