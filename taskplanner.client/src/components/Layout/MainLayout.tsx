import React from "react";
import { Outlet } from "react-router-dom";
import Sidebar from "./Sidebar";

const MainLayout: React.FC = () => {
    return (
        <div className="flex min-h-screen bg-slate-100">
            {/* Left Sidebar */}
            <Sidebar />

            {/* Right Content */}
            <main className="flex-1 overflow-y-auto p-6">
                <Outlet />
            </main>
        </div>
    );
};

export default MainLayout;