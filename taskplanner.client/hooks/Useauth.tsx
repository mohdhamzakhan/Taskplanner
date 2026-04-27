import React, { createContext, useContext, useState } from 'react';
import { AuthUser } from '../types';
import { getStoredUser, storeUser, logout as apiLogout } from '../src/services/api';

interface AuthContextType {
  user: AuthUser | null;
  setUser: (u: AuthUser) => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextType>({
  user: null,
  setUser: () => {},
  logout: () => {}
});

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUserState] = useState<AuthUser | null>(getStoredUser);

  const setUser = (u: AuthUser) => {
    storeUser(u);
    setUserState(u);
  };

  const logout = () => {
    apiLogout();
    setUserState(null);
  };

  return (
    <AuthContext.Provider value={{ user, setUser, logout }}>
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => useContext(AuthContext);