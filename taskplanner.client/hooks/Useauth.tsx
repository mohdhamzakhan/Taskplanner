import React, { createContext, useContext, useState } from 'react';
import type { AuthUser } from '../src/types';
import { api, getStoredUser, storeUser, clearUser } from '../src/services/api';

interface AuthContextType {
    user: AuthUser | null;
    setUser: (u: AuthUser) => void;
    logout: () => void;
}

const AuthContext = createContext<AuthContextType>({
    user: null,
    setUser: () => { },
    logout: () => { },
});

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
    const [user, setUserState] = useState<AuthUser | null>(() => getStoredUser());

    const setUser = (u: AuthUser) => {
        storeUser(u);
        setUserState(u);
    };

    // Records the logout, then clears storage. <PrivateLayout> handles navigation.
    const logout = () => {
        const token = getStoredUser()?.token;
        if (token) {
            api.post('/api/auth/logout', null, { headers: { Authorization: `Bearer ${token}` } })
                .catch(() => { });
        }
        clearUser();
        setUserState(null);
    };

    return (
        <AuthContext.Provider value={{ user, setUser, logout }}>
            {children}
        </AuthContext.Provider>
    );
};

export const useAuth = () => useContext(AuthContext);