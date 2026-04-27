import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider, useAuth } from '../hooks/useAuth';
import LoginPage from './components/pages/Loginpage';
import Sidebar from './components/Layout/Sidebar';
import Dashboard from './components/Dashboard/Dashboard';

import TaskList from './components/Tasks/Tasklist';
import TaskForm from './components/Tasks/Taskform';
import TaskDetail from './components/Tasks/Taskdetail';
import '../styles/global.css';

const PrivateLayout: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const { user } = useAuth();
  if (!user) return <Navigate to="/login" replace />;

  return (
    <div className="main-layout">
      <Sidebar />
      <div className="main-content">
        <div className="page-body">
          {children}
        </div>
      </div>
    </div>
  );
};

const AppRoutes: React.FC = () => {
  const { user } = useAuth();

  return (
    <Routes>
      <Route path="/login" element={user ? <Navigate to="/" replace /> : <LoginPage />} />
      <Route path="/" element={<PrivateLayout><Dashboard /></PrivateLayout>} />
      <Route path="/tasks" element={<PrivateLayout><TaskList /></PrivateLayout>} />
      <Route path="/tasks/new" element={<PrivateLayout><TaskForm /></PrivateLayout>} />
      <Route path="/tasks/:id" element={<PrivateLayout><TaskDetail /></PrivateLayout>} />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
};

const App: React.FC = () => (
  <AuthProvider>
    <BrowserRouter>
      <AppRoutes />
    </BrowserRouter>
  </AuthProvider>
);

export default App;