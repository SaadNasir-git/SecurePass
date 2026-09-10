import axios from "axios";
import { useEffect, useState } from "react";
import {
    CheckCircle,
    XCircle,
    Loader2,
    ArrowLeft,
    RefreshCw,
} from "lucide-react";
import { useNavigate } from "react-router";

const DeletePasswords = () => {
    const [status, setStatus] = useState<"idle" | "loading" | "success" | "error">(
        "idle"
    );
    const [errorMessage, setErrorMessage] = useState<string>("");
    const navigate = useNavigate();

    useEffect(() => {
        const deletePasswords = async () => {
            setStatus("loading");
            try {
                const res = await axios.delete(`/passwords/delete${location.search}`);
                if (res.status === 200) {
                    setStatus("success");
                } else {
                    setStatus("error");
                    setErrorMessage("Unexpected response from server.");
                }
            } catch (error: any) {
                setStatus("error");
                setErrorMessage(
                    error?.response?.data?.message ||
                    error?.message ||
                    "Failed to delete passwords. Please try again."
                );
            }
        };

        deletePasswords();
    }, []);

    const handleRetry = () => {
        window.location.reload();
    };

    const handleGoBack = () => {
        navigate("/dashboard");
    };

    // Loading State
    if (status === "loading") {
        return (
            <div className="min-h-screen bg-gradient-to-br from-slate-50 to-slate-100 flex items-center justify-center p-4">
                <div className="bg-white rounded-2xl shadow-xl max-w-md w-full p-8 text-center">
                    <div className="flex justify-center mb-6">
                        <div className="relative">
                            <div className="w-20 h-20 rounded-full bg-blue-50 flex items-center justify-center">
                                <Loader2 className="w-10 h-10 text-blue-600 animate-spin" />
                            </div>
                            <div className="absolute inset-0 rounded-full border-4 border-transparent border-t-blue-600 animate-spin" />
                        </div>
                    </div>
                    <h2 className="text-xl font-semibold text-slate-800 mb-2">
                        Deleting Passwords...
                    </h2>
                    <p className="text-slate-500 text-sm">
                        Please wait while we securely remove your passwords.
                    </p>
                    <div className="mt-6 h-1.5 w-full bg-slate-100 rounded-full overflow-hidden">
                        <div className="h-full bg-blue-600 rounded-full animate-pulse w-2/3" />
                    </div>
                </div>
            </div>
        );
    }

    // Success State
    if (status === "success") {
        return (
            <div className="min-h-screen bg-gradient-to-br from-green-50 to-emerald-50 flex items-center justify-center p-4">
                <div className="bg-white rounded-2xl shadow-xl max-w-md w-full p-8 text-center">
                    <div className="flex justify-center mb-6">
                        <div className="w-20 h-20 rounded-full bg-green-100 flex items-center justify-center">
                            <CheckCircle className="w-12 h-12 text-green-600" />
                        </div>
                    </div>
                    <h2 className="text-2xl font-bold text-slate-800 mb-2">
                        Successfully Deleted!
                    </h2>
                    <p className="text-slate-600 text-sm leading-relaxed">
                        All passwords associated with this request have been securely
                        removed from our system. Your data is safe.
                    </p>
                    <div className="mt-6 h-px bg-slate-200" />
                    <button
                        onClick={handleGoBack}
                        className="mt-6 inline-flex items-center gap-2 px-6 py-2.5 bg-slate-800 hover:bg-slate-700 text-white text-sm font-medium rounded-lg transition-colors duration-200"
                    >
                        <ArrowLeft className="w-4 h-4" />
                        Go Back
                    </button>
                </div>
            </div>
        );
    }

    // Error State
    if (status === "error") {
        return (
            <div className="min-h-screen bg-gradient-to-br from-red-50 to-rose-50 flex items-center justify-center p-4">
                <div className="bg-white rounded-2xl shadow-xl max-w-md w-full p-8 text-center">
                    <div className="flex justify-center mb-6">
                        <div className="w-20 h-20 rounded-full bg-red-100 flex items-center justify-center">
                            <XCircle className="w-12 h-12 text-red-600" />
                        </div>
                    </div>
                    <h2 className="text-2xl font-bold text-slate-800 mb-2">
                        Something Went Wrong
                    </h2>
                    <p className="text-slate-600 text-sm leading-relaxed">
                        {errorMessage || "We couldn't delete your passwords at this time."}
                    </p>
                    <div className="mt-6 h-px bg-slate-200" />
                    <div className="mt-6 flex flex-col sm:flex-row gap-3 justify-center">
                        <button
                            onClick={handleRetry}
                            className="inline-flex items-center justify-center gap-2 px-6 py-2.5 bg-red-600 hover:bg-red-700 text-white text-sm font-medium rounded-lg transition-colors duration-200"
                        >
                            <RefreshCw className="w-4 h-4" />
                            Try Again
                        </button>
                        <button
                            onClick={handleGoBack}
                            className="inline-flex items-center justify-center gap-2 px-6 py-2.5 bg-slate-200 hover:bg-slate-300 text-slate-700 text-sm font-medium rounded-lg transition-colors duration-200"
                        >
                            <ArrowLeft className="w-4 h-4" />
                            Go Back
                        </button>
                    </div>
                </div>
            </div>
        );
    }

    // Fallback idle state (shouldn't be visible for long)
    return (
        <div className="min-h-screen bg-slate-50 flex items-center justify-center p-4">
            <div className="bg-white rounded-2xl shadow-xl max-w-md w-full p-8 text-center">
                <div className="flex justify-center mb-6">
                    <div className="w-20 h-20 rounded-full bg-slate-100 flex items-center justify-center">
                        <Loader2 className="w-10 h-10 text-slate-400 animate-spin" />
                    </div>
                </div>
                <p className="text-slate-500 text-sm">Initializing...</p>
            </div>
        </div>
    );
};

export default DeletePasswords;