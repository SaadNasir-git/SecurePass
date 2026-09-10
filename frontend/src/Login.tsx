import axios from 'axios';
import React, { useCallback, useEffect, useState } from 'react';
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from './components/ui/card';
import { Field, FieldLabel } from './components/ui/field';
import { Button } from './components/ui/button';
import { RefreshCwIcon } from 'lucide-react';
import { InputOTP, InputOTPGroup, InputOTPSlot } from './components/ui/input-otp';
import { toast } from 'sonner';
import { useNavigate } from 'react-router';

interface LoginForm {
  email: string;
  password: string;
}

const LogIn = () => {
  const [formData, setFormData] = useState<LoginForm>({
    email: '',
    password: ''
  });
  const [errors, setErrors] = useState<Partial<Omit<LoginForm, 'rememberMe'>>>({});
  const [isLoading, setIsLoading] = useState(false);
  const [Id, setId] = useState<string | null>(null);

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]: value,
    }));
    setErrors((prev) => ({ ...prev, [name]: '' }));
  };

  const validate = (): boolean => {
    const newErrors: Partial<LoginForm> = {};

    if (!formData.email) {
      newErrors.email = 'Email is required';
    } else if (!/\S+@\S+\.\S+/.test(formData.email)) {
      newErrors.email = 'Please enter a valid email';
    }

    if (!formData.password) {
      newErrors.password = 'Password is required';
    }

    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleSubmit = async (e: React.FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    if (!validate()) return;

    setIsLoading(true);
    const res = await axios.post("/login", {
      email: formData.email,
      password: formData.password
    });
    setId(res.data.uniqueId);
    setIsLoading(false);
  };

  return (
    <>
      <div className="min-h-screen flex items-center justify-center bg-gradient-to-br from-slate-50 to-slate-200 px-4 sm:px-6 lg:px-8">
        <div className="w-full max-w-md space-y-6 bg-white p-8 rounded-2xl shadow-xl transition hover:shadow-2xl">
          {/* Header */}
          <div className="text-center">
            <h2 className="text-3xl font-extrabold text-slate-800">Welcome back</h2>
            <p className="mt-1 text-sm text-slate-500">
              Don't have an account?{' '}
              <a href="/signup" className="font-medium text-indigo-600 hover:text-indigo-500 transition">
                Sign up
              </a>
            </p>
          </div>

          {/* Form - CRUCIAL: method & action enable Chrome password manager */}
          <form
            onSubmit={handleSubmit}
            method="POST"
            action="#"
            className="space-y-5"
          >
            {/* Email */}
            <div>
              <label htmlFor="email" className="block text-sm font-medium text-slate-700">
                Email address
              </label>
              <input
                id="email"
                name="email"
                type="email"
                autoComplete="email"
                required
                value={formData.email}
                onChange={handleChange}
                className={`mt-1 w-full px-4 py-2 border ${errors.email ? 'border-red-500' : 'border-slate-300'
                  } rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-indigo-500 transition outline-none`}
                placeholder="you@example.com"
                aria-describedby="email-error"
              />
              {errors.email && (
                <p id="email-error" className="mt-1 text-sm text-red-600">
                  {errors.email}
                </p>
              )}
            </div>

            {/* Password - autoComplete="current-password" triggers the autofill */}
            <div>
              <label htmlFor="password" className="block text-sm font-medium text-slate-700">
                Password
              </label>
              <input
                id="password"
                name="password"
                type="password"
                autoComplete="current-password" // ✅ CRUCIAL: Triggers saved password autofill
                required
                value={formData.password}
                onChange={handleChange}
                className={`mt-1 w-full px-4 py-2 border ${errors.password ? 'border-red-500' : 'border-slate-300'
                  } rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-indigo-500 transition outline-none`}
                placeholder="••••••••"
                aria-describedby="password-error"
              />
              {errors.password && (
                <p id="password-error" className="mt-1 text-sm text-red-600">
                  {errors.password}
                </p>
              )}
            </div>

            {/* Remember Me & Forgot Password */}
            <div className="flex items-center justify-between">
              <div className="text-sm">
                <a href="/forgot-password" className="font-medium text-indigo-600 hover:text-indigo-500 transition">
                  Forgot password?
                </a>
              </div>
            </div>

            {/* Submit Button */}
            <button
              type="submit"
              disabled={isLoading}
              className="w-full flex justify-center py-2.5 px-4 border border-transparent rounded-lg shadow-sm text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 transition disabled:opacity-70 disabled:cursor-not-allowed"
            >
              {isLoading ? (
                <span className="flex items-center">
                  <svg
                    className="animate-spin -ml-1 mr-2 h-4 w-4 text-white"
                    xmlns="http://www.w3.org/2000/svg"
                    fill="none"
                    viewBox="0 0 24 24"
                  >
                    <circle
                      className="opacity-25"
                      cx="12"
                      cy="12"
                      r="10"
                      stroke="currentColor"
                      strokeWidth="4"
                    ></circle>
                    <path
                      className="opacity-75"
                      fill="currentColor"
                      d="M4 12a8 8 0 018-8v4a4 4 0 00-4 4H4z"
                    ></path>
                  </svg>
                  Signing in...
                </span>
              ) : (
                'Sign in'
              )}
            </button>
          </form>
        </div>
      </div>
      {Id && (
        <InputOTPForm setId={setId} Id={Id} />
      )}
    </>
  );
};

export default LogIn;


export function InputOTPForm({ setId, Id }: { setId: React.Dispatch<React.SetStateAction<string | null>>, Id: string }) {
  const [timeLeft, setTimeLeft] = useState(30);
  const [Otp, setOtp] = useState<string>("");
  const navigate = useNavigate();

  useEffect(() => {
    if (timeLeft === 0) return

    const timer = setInterval(() => {
      setTimeLeft((prev) => prev - 1)
    }, 1000)

    return () => clearInterval(timer)
  }, [timeLeft])

  const handleResend = useCallback(async () => {
    const res = await axios.get(`/resend-email?id=${Id}`);
    setId(res.data.uniqueId);
    setTimeLeft(30);
  }, [Id])

  const handleSubmit = useCallback(async () => {
    const res = await axios.post("verify", {
      id: Id,
      otp: Otp
    });
    toast.success(res.data);
    navigate("/dashboard");
  }, [Id, Otp])

  return (
    <div className="w-full h-[100vh] fixed top-0 right-0 flex justify-center items-center backdrop-blur-lg">
      <Card className="mx-auto max-w-md">
        <CardHeader>
          <CardTitle>Verify your login</CardTitle>
          <CardDescription>
            Enter the verification code we sent to your email address.
          </CardDescription>
        </CardHeader>

        <CardContent>
          <Field>
            <div className="flex items-center justify-between">
              <FieldLabel htmlFor="otp-verification">
                Verification code
              </FieldLabel>

              <Button
                type="button"
                variant="outline"
                size="xs"
                onClick={handleResend}
                disabled={timeLeft > 0}
              >
                <RefreshCwIcon />

                {timeLeft > 0
                  ? `Resend Code (${timeLeft}s)`
                  : "Resend Code"}
              </Button>
            </div>

            <InputOTP onChange={(value) => setOtp(value)} maxLength={6} id="otp-verification" required>
              <InputOTPGroup className="*:data-[slot=input-otp-slot]:h-12 *:data-[slot=input-otp-slot]:w-11 *:data-[slot=input-otp-slot]:text-xl">
                <InputOTPSlot index={0} />
                <InputOTPSlot index={1} />
                <InputOTPSlot index={2} />
                <InputOTPSlot index={3} />
                <InputOTPSlot index={4} />
                <InputOTPSlot index={5} />
              </InputOTPGroup>
            </InputOTP>
          </Field>
        </CardContent>

        <CardFooter>
          <Field>
            <Button type="button" onClick={handleSubmit} className="w-full">
              Verify
            </Button>
          </Field>
        </CardFooter>
      </Card>
    </div>
  )
}