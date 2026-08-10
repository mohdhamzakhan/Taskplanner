import React, { createContext, useContext, useState } from 'react';
import {
    AuthUser
} from '../src/types';
import { getStoredUser, storeUser, clearUser } from '../src/services/api';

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

    // Clears storage only — navigation handled by <PrivateLayout>
    const logout = () => {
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