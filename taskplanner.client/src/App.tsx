import React from "react";
import {
    BrowserRouter,
    Routes,
    Route,
    Navigate,
    Outlet,
} from "react-router-dom";
import ActivityCalendar from "./components/pages/ActivityCalendar"
import { AuthProvider, useAuth } from "../hooks/useauth";

import LoginPage from "./components/pages/Loginpage";
import Sidebar from "./components/Layout/Sidebar";
import Dashboard from "./components/Dashboard/Dashboard";
import TaskList from "./components/Tasks/Tasklist";
import TaskForm from "./components/Tasks/Taskform";
import TaskDetail from "./components/Tasks/Taskdetail";
import AiSuggestionsPage from "./components/pages/Aisuggestionspage";
import AiScanProvider from "./providers/AiScanProvider";
import AuditPage from "./components/pages/AuditPage";

const PrivateLayout: React.FC = () => {
    const { user } = useAuth();

    if (!user) return <Navigate to="/login" replace />;

    return (
        <div className="h-screen overflow-hidden bg-slate-100 flex">
            {/* Fixed Sidebar */}
            <div className="h-screen w-72 shrink-0">
                <Sidebar />
            </div>

            {/* Fixed Right Side */}
            <main className="flex-1 h-screen overflow-hidden">
                {/* Only inner content scrolls if needed */}
                <div className="h-full overflow-y-auto p-6">
                    <div className="mx-auto max-w-7xl">
                        <Outlet />
                    </div>
                </div>
            </main>
        </div>
    );
};

const AppRoutes: React.FC = () => {
    const { user } = useAuth();

    return (
        <Routes>
            {/* Login */}
            <Route
                path="/login"
                element={user ? <Navigate to="/" replace /> : <LoginPage />}
            />

            {/* Protected Layout */}
            <Route path="/" element={<PrivateLayout />}>
                <Route index element={<Dashboard />} />
                <Route path="tasks" element={<TaskList />} />
                <Route path="tasks/new" element={<TaskForm />} />
                <Route path="tasks/:id" element={<TaskDetail />} />
                <Route path="tasks/:id" element={<TaskDetail />} />
                <Route path="calendar" element={<ActivityCalendar />} />
                <Route path="ai-suggestion" element={<AiSuggestionsPage />} />
                <Route path="audit" element={<AuditPage />} />  
            </Route>

            {/* Fallback */}
            <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
    );
};

const App: React.FC = () => {
    return (
        <AuthProvider>
            <AiScanProvider>
                <BrowserRouter>
                    <AppRoutes />
                </BrowserRouter>
            </AiScanProvider>
        </AuthProvider>
    );
};

export default App;