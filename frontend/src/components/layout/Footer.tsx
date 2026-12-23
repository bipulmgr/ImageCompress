import { FileText } from "lucide-react";
import { Link } from "react-router-dom";

export function Footer() {
  return (
    <footer className="border-t bg-slate-50 mt-16">
      <div className="container mx-auto px-4 py-12">
        <div className="grid grid-cols-1 md:grid-cols-4 gap-8">
          <div className="md:col-span-2">
            <div className="flex items-center gap-2 font-bold text-xl text-primary mb-3">
              <div className="flex items-center justify-center w-8 h-8 rounded-lg bg-primary text-white">
                <FileText className="w-4 h-4" />
              </div>
              PDFTools
            </div>
            <p className="text-sm text-muted-foreground max-w-xs">
              Fast, free, and private PDF and image processing tools. Your files never leave your browser until you hit process.
            </p>
          </div>

          <div>
            <h4 className="font-semibold text-sm mb-3">PDF Tools</h4>
            <ul className="space-y-2 text-sm text-muted-foreground">
              {["merge-pdf", "split-pdf", "compress-pdf", "rotate-pdf", "watermark-pdf"].map((slug) => (
                <li key={slug}>
                  <Link to={`/tools/${slug}`} className="hover:text-primary capitalize transition-colors">
                    {slug.replace(/-/g, " ")}
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          <div>
            <h4 className="font-semibold text-sm mb-3">Image Tools</h4>
            <ul className="space-y-2 text-sm text-muted-foreground">
              {["compress-image", "image-to-webp", "image-to-png", "image-to-jpg", "resize-image"].map((slug) => (
                <li key={slug}>
                  <Link to={`/tools/${slug}`} className="hover:text-primary capitalize transition-colors">
                    {slug.replace(/-/g, " ")}
                  </Link>
                </li>
              ))}
            </ul>
          </div>
        </div>

        <div className="border-t mt-8 pt-6 text-center text-xs text-muted-foreground">
          © {new Date().getFullYear()} PDFTools. All processing happens securely on our servers.
        </div>
      </div>
    </footer>
  );
}
