'use client'

import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import * as z from 'zod'
import { Button } from './ui/button'
import {
  Form,
  FormControl,
  FormField,
  FormItem,
  FormMessage,
} from '../components/ui/form'
import { Input } from '../components/ui/input'
import { Eye, EyeClosed, Plus } from 'lucide-react'
import React, { useState, useEffect, type SetStateAction, useCallback } from 'react'
import { toast } from 'sonner'
import axios, { AxiosError } from 'axios'
import type { data } from '../types/global'
import { useSecretKey } from '../Store'

const initial = {
  id: '',
  site: '',
  userName: '',
  password: ''
}

// Form schema with validation
const formSchema = z.object({
  id: z.string().optional(),
  site: z.string().url({ message: 'Please enter a valid URL' }),
  userName: z.string().min(2, { message: 'userName must be at least 2 characters' }),
  password: z.string().min(8, { message: 'Password must be at least 8 characters' })
})

type FormData = z.infer<typeof formSchema>

interface PasswordFormProps {
  formData: {
    id?: string
    site: string
    userName: string
    password: string
  }
  setFormData: React.Dispatch<React.SetStateAction<data>>
  isLoading: boolean
  passwords: data[]
  setPassword: React.Dispatch<SetStateAction<data[]>>
}

export default function PasswordForm({
  formData,
  setFormData,
  isLoading,
  passwords,
  setPassword
}: PasswordFormProps) {
  const [showPassword, setShowPassword] = useState(false)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const secretKey = useSecretKey()

  const form = useForm<FormData>({
    resolver: zodResolver(formSchema),
    defaultValues: {
      site: formData.site,
      userName: formData.userName,
      password: formData.password
    }
  })

  // Update form values when formData changes
  useEffect(() => {
    form.reset({
      id: formData.id,
      site: formData.site,
      userName: formData.userName,
      password: formData.password
    })
  }, [formData, form])

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target
    setFormData({ ...formData, [name]: value })
    form.setValue(name as keyof FormData, value)
  }

  const onSubmit = useCallback(async (data: FormData) => {
    try {
      if (data.id) {
        axios.put('/passwords', {
          id: data.id,
          userName: data.userName,
          site: data.site,
          password: data.password,
        }, {
          headers: {
            secretKey: secretKey.get
          }
        })
        form.reset(initial)
        setFormData(initial)
        setPassword([...passwords, { password: data.password, site: data.site, userName: data.userName, id: data.id }])
        toast.success('Password has been updated successfully')
        return
      }
      if (!data.password || !data.site || !data.userName) {
        toast.error('All data is required')
        return
      }
      setIsSubmitting(true)
      const res = await axios.post('/passwords', {
        site: data.site,
        userName: data.userName,
        password: data.password,
      }, {
        headers: {
          secretKey: secretKey.get
        }
      })
      if (res.status == 200) {
        setPassword([...passwords, { password: data.password, site: data.site, userName: data.userName, id: res.data.id }])
        form.reset(initial)
        toast.success(res.data.message)
      }
    } catch (error) {
      if (error instanceof AxiosError) {
        toast.error(error.message)
      }
    } finally {
      setIsSubmitting(false)
    }
  },[secretKey.get, passwords])

  return (
    <Form {...form}>
      <form onSubmit={form.handleSubmit(onSubmit)} className="w-full">
        {/* Website URL Field */}
        <FormField
          control={form.control}
          name="site"
          render={({ field }) => (
            <FormItem>
              <label htmlFor="site" className="sr-only">Website URL</label>
              <FormControl>
                <Input
                  type="url"
                  id="site"
                  placeholder="Enter website URL"
                  className="rounded-full border border-green-500 w-full p-4 py-1 my-4"
                  {...field}
                  onChange={handleChange}
                  readOnly={isSubmitting}
                  required
                />
              </FormControl>
              <FormMessage className="text-slate-600 dark:text-slate-400 text-sm" />
            </FormItem>
          )}
        />

        <div className="flex flex-col gap-4 md:flex-row">
          {/* userName Field */}
          <FormField
            control={form.control}
            name="userName"
            render={({ field }) => (
              <FormItem className="w-full">
                <label htmlFor="userName" className="sr-only">userName</label>
                <FormControl>
                  <Input
                    type="text"
                    id="userName"
                    placeholder="Enter userName"
                    className="rounded-full border border-green-500 w-full p-4 py-1"
                    {...field}
                    onChange={handleChange}
                    readOnly={isSubmitting}
                    required
                  />
                </FormControl>
                <FormMessage className="text-slate-600 dark:text-slate-400 text-sm" />
              </FormItem>
            )}
          />

          {/* Password Field with Toggle */}
          <FormField
            control={form.control}
            name="password"
            render={({ field }) => (
              <FormItem className="w-full">
                <div className="h-max w-full relative">
                  <label htmlFor="password" className="sr-only">Password</label>
                  <FormControl>
                    <Input
                      id="password"
                      placeholder="Enter password"
                      type={showPassword ? "text" : "password"}
                      className="rounded-full border border-green-500 w-full p-4 py-1 pr-12"
                      {...field}
                      onChange={handleChange}
                      readOnly={isSubmitting}
                      required
                    />
                  </FormControl>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    onClick={() => setShowPassword(!showPassword)}
                    aria-label={showPassword ? "Hide password" : "Show password"}
                    className="absolute top-1/2 right-3 -translate-y-1/2 h-8 w-8 p-0"
                  >
                    {showPassword ? (
                      <EyeClosed className="h-5 w-5" />
                    ) : (
                      <Eye className="h-5 w-5" />
                    )}
                  </Button>
                </div>
                <FormMessage className="text-slate-600 dark:text-slate-400 text-sm" />
              </FormItem>
            )}
          />
        </div>

        {/* Submit Button */}
        <Button
          type="submit"
          disabled={isLoading || isSubmitting || secretKey.get === null}
          className="disabled:bg-slate-700 disabled:cursor-not-allowed flex items-center gap-1.5 bg-green-500 w-max py-1 px-4 rounded-full mx-auto mt-5 cursor-pointer"
        >
          <Plus width={30} height={30} />
          <span className="font-bold text-white">
            {isSubmitting ? "Processing..." : formData.id ? "Update" : "Save"}
          </span>
        </Button>
      </form>
    </Form>
  )
}