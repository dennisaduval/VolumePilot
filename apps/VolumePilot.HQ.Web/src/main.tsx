import React from "react";
import { createRoot } from "react-dom/client";
import { App } from "./App";
import { PlatformApp } from "./PlatformApp";
import "./styles.css";

const rootElement = document.getElementById("root");

if (!rootElement) {
  throw new Error("The application root element was not found.");
}

createRoot(rootElement).render(
  <React.StrictMode>
    {window.location.pathname === "/platform" ||
    window.location.pathname === "/platform/" ? (
      <PlatformApp />
    ) : (
      <App />
    )}
  </React.StrictMode>,
);
