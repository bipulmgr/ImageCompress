import { BrowserRouter, Routes, Route } from "react-router-dom";
import { Layout } from "@/components/layout/Layout";
import { HomePage } from "@/pages/HomePage";
import { ToolPage } from "@/pages/ToolPage";

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<Layout />}>
          <Route index element={<HomePage />} />
          <Route path="/tools/:slug" element={<ToolPage />} />
        </Route>
      </Routes>
    </BrowserRouter>
  );
}
