import PasswordForm from "./components/Form";
import Passwords from "./components/Password";
import { useEffect, useState } from "react";
import Bar from "./components/Bar";
import SetPassword from "./components/Popup";
import type { data } from "./types/global";
import { useSecretKey } from "./Store";

const Dashboard = () => {
    const [FormData, setFormData] = useState<data>(
        {
            site: '',
            userName: '',
            password: ''
        });
    const [isLoading, setisLoading] = useState(true)
    const [showpopup, setShowPopup] = useState(false)
    const [passwords, setPasswords] = useState<data[]>([])
    const secretKey = useSecretKey();

    useEffect(() => {
        if (secretKey.get == null) {
            setShowPopup(true);
        }
    }, []);

    return (
        <main className="overflow-x-hidden w-full bg-white min-h-[600px]">
            <div className="container md:w-[70%] mx-auto overflow-x-hidden">

                <article className="p-3 w-full text-center">
                    <h1 className="text-4xl font-bold mb-2">
                        <span className="text-green-500">&lt;</span>
                        <span>Secure</span>
                        <span className="text-green-500">PASS/&gt;</span>
                    </h1>
                    <p className="text-gray-600">Your secure password management solution</p>

                    <section aria-labelledby="password-form-heading" className="mx-3 sm:mx-10">
                        <h2 id="password-form-heading" className="sr-only">Password Entry Form</h2>

                        <PasswordForm formData={FormData} setFormData={setFormData} isLoading={isLoading} passwords={passwords} setPassword={setPasswords} />

                        <Passwords setFormData={setFormData} passwords={passwords} setpasswords={setPasswords} />

                        <Bar setshowpopup={setShowPopup} />

                        {
                            showpopup && <SetPassword setshowpopup={setShowPopup} setIsLoading={setisLoading} setPasswords={setPasswords} />
                        }
                    </section>
                </article>
            </div>
        </main>
    );
}

export default Dashboard;