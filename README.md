# PDF & Image Tools

A full-stack PDF and image processing application built with **ASP.NET Core 9 Minimal API** and **React 18 + TailwindCSS + shadcn/ui**.

---

## Features

### PDF Tools
| Tool | Endpoint | Description |
|---|---|---|
| Merge PDF | `POST /pdf/merge` | Combine multiple PDFs into one |
| Split PDF | `POST /pdf/split` | Split into per-page ZIP archive |
| Compress PDF | `POST /pdf/compress` | Reduce file size with max compression |
| Rotate PDF | `POST /pdf/rotate` | Rotate any or all pages (90/180/270°) |
| Watermark | `POST /pdf/watermark` | Diagonal text watermark with opacity control |
| Protect PDF | `POST /pdf/protect` | AES-256 password encryption |
| Unlock PDF | `POST /pdf/unlock` | Remove password protection |
| Page Numbers | `POST /pdf/page-numbers` | Stamp page numbers on every page |
| Organize PDF | `POST /pdf/organize` | Reorder or delete pages |
| Extract Pages | `POST /pdf/extract-pages` | Pull specific pages into a new PDF |
| Crop PDF | `POST /pdf/crop` | Trim page margins |
| Grayscale PDF | `POST /pdf/grayscale` | Convert to black and white |
| PDF to PDF/A | `POST /pdf/to-pdf-a` | Convert for long-term archiving |
| Extract Text | `POST /pdf/extract-text` | Get raw text content |
| PDF Metadata | `POST /pdf/metadata` | View title, author, page count |
| Images → PDF | `POST /pdf/images-to-pdf` | JPG/PNG/WebP images into a PDF |
| PDF → Images | `POST /pdf/pdf-to-images` | Each page as a JPG (ZIP) ¹ |

> ¹ Requires **Ghostscript** installed on the host (included in Docker image).

### Image Tools
| Tool | Endpoint | Description |
|---|---|---|
| Compress | `POST /image/compress` | Smart lossy compression |
| Compress & Save | `POST /image/compress-save` | Compress and save to server |
| To WebP | `POST /image/to-webp` | Convert to modern WebP format |
| To PNG | `POST /image/to-png` | Convert to lossless PNG |
| To JPG | `POST /image/to-jpg` | Convert to JPG with quality slider |
| Resize | `POST /image/resize` | Resize to exact dimensions |
| Grayscale | `POST /image/grayscale` | Remove all colour |
| Bulk to WebP | `POST /image/bulk-to-webp` | Convert many images at once |

---

## Tech Stack

### Backend
- **.NET 9** — ASP.NET Core Minimal API
- **itext7 8.x** — PDF manipulation (merge, split, encrypt, watermark, …)
- **Magick.NET 14.x** — Image processing and PDF→image rendering
- **Swashbuckle** — Swagger / OpenAPI UI

### Frontend
- **React 18** + **TypeScript**
- **Vite 5** — dev server and production bundler
- **TailwindCSS 3** — utility-first styling
- **shadcn/ui** — accessible component primitives
- **React Router 6** — client-side routing
- **TanStack Query** + **Axios** — data fetching
- **React Dropzone** — drag-and-drop file uploads
- **Lucide React** — icons

### Infrastructure
- **Docker** — multi-stage builds for both services
- **Nginx** — production reverse proxy with TLS, rate-limiting, and caching
- **Dependabot** — weekly automated dependency updates via GitHub PRs

---

## Project Structure

```
ImageCompress/
├── Endpoints/
│   ├── ImageEndpoints.cs        # Image tool routes
│   └── PdfEndpoints.cs          # PDF tool routes
├── Services/
│   ├── ImageCompressionService.cs
│   └── PdfService.cs
├── Properties/
│   └── launchSettings.json
├── wwwroot/                     # Uploaded / processed files
├── frontend/
│   ├── src/
│   │   ├── components/
│   │   │   ├── layout/          # Header, Footer, Layout
│   │   │   ├── tools/           # FileDropzone, OptionsPanel, ResultSection
│   │   │   └── ui/              # shadcn Button, Card, Badge, Slider, …
│   │   ├── lib/
│   │   │   ├── tools.ts         # All 25 tool definitions (drives the UI)
│   │   │   ├── api.ts           # processTool() + downloadBlob()
│   │   │   └── utils.ts
│   │   ├── pages/
│   │   │   ├── HomePage.tsx     # Tool grid with category tabs + search
│   │   │   └── ToolPage.tsx     # Generic tool page (one component, all tools)
│   │   └── types/index.ts
│   ├── Dockerfile
│   ├── nginx.conf               # Nginx config for the frontend container
│   ├── package.json
│   ├── tailwind.config.ts
│   └── vite.config.ts           # Dev proxy: /pdf & /image → backend
├── nginx/
│   └── nginx.prod.conf          # Production reverse proxy (TLS, rate-limit)
├── Dockerfile                   # Backend multi-stage build
├── docker-compose.yml           # Local development
├── docker-compose.prod.yml      # Production
├── .github/
│   └── dependabot.yml
├── ImageCompressApi.csproj
├── Program.cs
└── appsettings.json
```

---

## Getting Started

### Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) *(for Docker workflows)*

---

### Option A — Run locally without Docker

**1. Start the backend**
```bash
cd "ImageCompress"
dotnet watch run
# API available at http://localhost:5067
# Swagger UI at  http://localhost:5067/swagger
```

**2. Start the frontend**
```bash
cd "ImageCompress/frontend"
npm install
npm run dev
# App available at http://localhost:5173
```

The Vite dev server proxies `/pdf` and `/image` requests to the backend automatically — no extra configuration needed.

---

### Option B — Docker (local development)

```bash
docker compose up --build
```

| Service | URL |
|---|---|
| Frontend (Vite HMR) | <http://localhost:5173> |
| Backend API | <http://localhost:5067> |
| Swagger UI | <http://localhost:5067/swagger> |

Stop everything:
```bash
docker compose down
```

---

### Option C — Docker (production)

**1. Prepare TLS certificates**

Place your certificate files in `nginx/certs/`:
```
nginx/certs/fullchain.pem
nginx/certs/privkey.pem
```

> For Let's Encrypt, run `certbot certonly --standalone -d yourdomain.com` and copy the output files.

**2. Create an `.env` file** *(optional — override defaults)*
```env
ASPNETCORE_ENVIRONMENT=Production
```

**3. Deploy**
```bash
docker compose -f docker-compose.prod.yml up -d --build
```

| URL | Service |
|---|---|
| `https://yourdomain.com` | React frontend |
| `https://yourdomain.com/pdf/...` | PDF API |
| `https://yourdomain.com/image/...` | Image API |
| `https://yourdomain.com/swagger` | API docs |

**4. View logs**
```bash
docker compose -f docker-compose.prod.yml logs -f api
docker compose -f docker-compose.prod.yml logs -f nginx
```

**5. Update a running deployment**
```bash
git pull
docker compose -f docker-compose.prod.yml up -d --build
```

**6. Stop**
```bash
docker compose -f docker-compose.prod.yml down
```

---

## API Reference

All endpoints accept `multipart/form-data`. A single file is bound to the `file` field; multiple files use the `files` field. Options are passed as **query parameters**.

**Example — compress a PDF:**
```bash
curl -X POST http://localhost:5067/pdf/compress \
  -F "file=@document.pdf" \
  -o compressed.pdf
```

**Example — merge two PDFs:**
```bash
curl -X POST http://localhost:5067/pdf/merge \
  -F "files=@first.pdf" \
  -F "files=@second.pdf" \
  -o merged.pdf
```

**Example — watermark with custom text:**
```bash
curl -X POST "http://localhost:5067/pdf/watermark?text=DRAFT&opacity=0.4" \
  -F "file=@report.pdf" \
  -o watermarked.pdf
```

**Example — compress an image:**
```bash
curl -X POST http://localhost:5067/image/compress \
  -F "file=@photo.jpg" \
  -o compressed.jpg
```

Full interactive documentation is available at `/swagger` when the backend is running.

---

## Configuration

The backend reads configuration from `appsettings.json` and environment variables. No third-party service keys are required for core functionality.

| Variable | Description | Default |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development` or `Production` | `Production` (Docker) |
| `ASPNETCORE_URLS` | Listening address | `http://+:8080` |

---

## Dependabot

Dependabot is configured to open weekly pull requests for:
- **NuGet** packages (grouped: Microsoft packages, Magick.NET)
- **GitHub Actions** workflows

Configuration: [`.github/dependabot.yml`](.github/dependabot.yml)

---

## License

MIT
