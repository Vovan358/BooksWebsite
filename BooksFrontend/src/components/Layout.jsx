import { motion as Motion } from "framer-motion";
import { useEffect, useState } from "react";
import { Outlet, useLocation } from "react-router-dom";
import Breadcrumbs from "./Breadcrumbs";
import { useToast } from "../context/useToast";
import Header from "./Header";
import PageSkeleton from "./PageSkeleton";

const LOADING_PATHS = new Set(["/", "/catalogue", "/leaderboard"]);

function Layout() {
  const location = useLocation();
  const { showToast } = useToast();
  useEffect(() => {
    const warn = () => showToast("Статистика обновляется с задержкой.");
    window.addEventListener("statistics:delayed", warn);
    return () => window.removeEventListener("statistics:delayed", warn);
  }, [showToast]);
  return (
    <div className="app-layout">
      <Header />
      <Page key={location.pathname} path={location.pathname} />
    </div>
  );
}

function Page({ path }) {
  const [isPageLoading, setIsPageLoading] = useState(() => LOADING_PATHS.has(path));
  useEffect(() => {
    if (!isPageLoading) return;
    const timer = setTimeout(() => setIsPageLoading(false), 450);
    return () => clearTimeout(timer);
  }, [isPageLoading]);

  return isPageLoading ? (
        <PageSkeleton />
      ) : (
        <Motion.div
          initial={{ opacity: 0, y: -22 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.32, ease: "easeOut" }}
        >
          <Breadcrumbs />
          <Outlet />
        </Motion.div>
      );
}

export default Layout;
