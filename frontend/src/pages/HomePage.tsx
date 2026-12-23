import { useState, useMemo } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { Search } from "lucide-react";
import { TOOLS, CATEGORIES } from "@/lib/tools";
import type { ToolCategory } from "@/types";
import { cn } from "@/lib/utils";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";

export function HomePage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [query, setQuery] = useState("");
  const activeCategory = (searchParams.get("category") ?? "all") as ToolCategory | "all";

  const filtered = useMemo(() => {
    let list = activeCategory === "all" ? TOOLS : TOOLS.filter((t) => t.category === activeCategory);
    if (query.trim()) {
      const q = query.toLowerCase();
      list = list.filter(
        (t) => t.name.toLowerCase().includes(q) || t.description.toLowerCase().includes(q)
      );
    }
    return list;
  }, [activeCategory, query]);

  return (
    <div>
      {/* Hero */}
      <section className="relative overflow-hidden bg-gradient-to-br from-blue-50 via-white to-purple-50 border-b">
        <div className="container mx-auto px-4 py-20 text-center">
          <Badge variant="secondary" className="mb-4 text-xs px-3 py-1">
            Free · Fast · Private
          </Badge>
          <h1 className="text-4xl md:text-6xl font-extrabold tracking-tight text-slate-900 mb-4">
            Every PDF & Image tool<br />
            <span className="text-primary">you'll ever need</span>
          </h1>
          <p className="text-lg text-muted-foreground max-w-xl mx-auto mb-8">
            Merge, split, compress, convert, rotate, watermark, protect — and much more.
            All tools work directly in your browser.
          </p>

          {/* Search */}
          <div className="relative max-w-md mx-auto">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
            <Input
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Search tools…"
              className="pl-9 h-12 text-base shadow-sm"
            />
          </div>
        </div>

        {/* Decorative blobs */}
        <div className="absolute -top-24 -right-24 w-96 h-96 bg-blue-200 rounded-full mix-blend-multiply filter blur-3xl opacity-30 pointer-events-none" />
        <div className="absolute -bottom-24 -left-24 w-96 h-96 bg-purple-200 rounded-full mix-blend-multiply filter blur-3xl opacity-30 pointer-events-none" />
      </section>

      {/* Category tabs */}
      <section className="sticky top-16 z-30 bg-white border-b shadow-sm">
        <div className="container mx-auto px-4">
          <div className="flex items-center gap-1 overflow-x-auto py-3 no-scrollbar">
            {CATEGORIES.map((cat) => (
              <button
                key={cat.id}
                onClick={() => {
                  setSearchParams(cat.id === "all" ? {} : { category: cat.id });
                  setQuery("");
                }}
                className={cn(
                  "shrink-0 px-4 py-1.5 rounded-full text-sm font-medium transition-colors whitespace-nowrap",
                  activeCategory === cat.id
                    ? "bg-primary text-white shadow-sm"
                    : "text-muted-foreground hover:bg-slate-100"
                )}
              >
                {cat.label}
              </button>
            ))}
          </div>
        </div>
      </section>

      {/* Tool grid */}
      <section className="container mx-auto px-4 py-10">
        {filtered.length === 0 ? (
          <div className="text-center py-20 text-muted-foreground">
            <p className="text-lg">No tools match "{query}"</p>
          </div>
        ) : (
          <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5 gap-4">
            {filtered.map((tool) => (
              <Link
                key={tool.id}
                to={`/tools/${tool.slug}`}
                className="group flex flex-col items-start p-5 rounded-2xl border bg-white hover:shadow-lg hover:-translate-y-0.5 transition-all duration-200"
              >
                {/* Icon badge */}
                <div className={cn("flex items-center justify-center w-12 h-12 rounded-xl text-2xl mb-4", tool.color)}>
                  {tool.icon}
                </div>

                <h3 className={cn("font-semibold text-sm mb-1 group-hover:text-primary transition-colors", tool.textColor)}>
                  {tool.name}
                </h3>
                <p className="text-xs text-muted-foreground leading-snug line-clamp-2">
                  {tool.description}
                </p>
              </Link>
            ))}
          </div>
        )}
      </section>

      {/* Stats strip */}
      <section className="bg-primary text-white mt-4">
        <div className="container mx-auto px-4 py-10 grid grid-cols-2 md:grid-cols-4 gap-6 text-center">
          {[
            { label: "Tools available", value: `${TOOLS.length}+` },
            { label: "File formats", value: "10+" },
            { label: "Max file size", value: "100 MB" },
            { label: "Processing time", value: "< 5s" },
          ].map((stat) => (
            <div key={stat.label}>
              <div className="text-3xl font-extrabold">{stat.value}</div>
              <div className="text-sm text-blue-100 mt-1">{stat.label}</div>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}
