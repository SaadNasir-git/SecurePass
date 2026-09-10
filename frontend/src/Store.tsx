import { create } from 'zustand'

interface useSecretKey {
    get: string | null;
    set: (secretKey: string) => void;
}

export const useSecretKey = create<useSecretKey>((set) => ({
    get: null,
    set: (secretKey: string) => {
        set(() => ({
            get: secretKey
        }))
    }
}));