# Music Albums Web Application

ASP.NET Core 10 JSON API with a React and TypeScript frontend for tracking music albums. Album data is stored in PostgreSQL, and pending Entity Framework Core migrations are applied when the API starts.

## Run locally

Install the .NET 10 SDK, Node.js, and Docker. Generate the admin credentials once, then start PostgreSQL and the API:

```powershell
dotnet run -- --initialize-admin
docker compose up -d
dotnet run
```

The initializer creates a random `admin-...@example.com` email and a strong password, then stores the email and an ASP.NET Core password hash in the git-ignored `.env` file. The password is printed only once; save it because it cannot be recovered from the hash. Keep the `.env` file private and do not commit or share it. Existing `.env` files are never overwritten by the initializer.

The app's album pages and API require sign-in. Use the generated credentials at the sign-in screen; the session is held in an HTTP-only cookie and expires after eight hours. In production, serve the app over HTTPS and provide `ADMIN_EMAIL` and `ADMIN_PASSWORD_HASH` through the deployment's secret configuration instead of a local `.env` file.

Album suggestions use Groq's Chat Completions API with `openai/gpt-oss-20b` by default, a Developer-plan production model with JSON response support. Set `GROQ_API_KEY` in the git-ignored `.env` file or as a server environment variable; `GROQ_MODEL` can optionally override the model. Keep this key server-side and never add it to frontend/Vite configuration. The app automatically requests four recommendations based on the albums matching the active search and format filters. Album titles, artists, genres, and release years from that view, plus titles and artists for owned-album exclusion, are sent to Groq; notes and other fields are not. The key must be configured for recommendations to work.

In a second terminal, install frontend dependencies and start Vite:

```powershell
cd ClientApp
npm install
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/api` to `http://localhost:5000` by default. If ASP.NET uses another address, set `ASPNETCORE_URLS` to that address before starting Vite.

The default development database is `localhost:5433`, database `albums`, user `albums`, and password `albums_dev`. Override it with:

```powershell
$env:ConnectionStrings__AlbumsDb = "Host=server;Port=5432;Database=albums;Username=user;Password=password"
dotnet run
```

## Checks

```powershell
dotnet test AlbumsWebApp.Tests
cd ClientApp
npm run lint
npm test
npm run build
```

The frontend production build is emitted to `wwwroot`. Publishing the ASP.NET application automatically runs `npm ci` and `npm run build` first:

```powershell
dotnet publish -c Release
```

The published ASP.NET application serves both `/api/albums` and the React SPA.

## Publish the container image

The `Publish container image` workflow runs the .NET and frontend checks, then builds and publishes the image to GitHub Container Registry when code is pushed to `master`. It also publishes version tags created by Release Please, supports directly pushed version tags, and can be started manually from the Actions tab. No Azure credentials or extra repository secrets are required; the workflow uses its `GITHUB_TOKEN` with package write permission.

The image is published as `ghcr.io/<owner>/<repository>` with a commit SHA tag. Pushes to the default branch also update `latest`; version tags publish the matching version tag.

The first published package is private by default. To make it public, open the package under the repository's **Packages** and change its visibility in package settings.

GHCR stores the image but does not run the application or provide its PostgreSQL database. To run the image, deploy it to a hosting service and configure the required database connection and secrets as environment variables. Never bake credentials or API keys into the image.

## Releases

Releases use [Conventional Commits](https://www.conventionalcommits.org/). Push or merge commits to `master` using `feat:` for features, `fix:` for fixes, and `perf:` for performance improvements. These produce minor or patch version bumps; a `!` after the type or a `BREAKING CHANGE:` footer produces a major bump. Other commit types such as `docs:` and `chore:` do not trigger a release.

The Release Please workflow opens or updates a release pull request with the next semantic version and generated `CHANGELOG.md` entry. Review and merge that pull request to create the corresponding GitHub Release and version tag. The current version is recorded in `version.txt` and is used by the .NET build.

## Multi-agent development workflow

This workspace includes a Copilot workflow for implementing a feature or bug fix with separate coding, review, and testing roles. In VS Code Chat, run `/albums-workflow` and describe the task and acceptance criteria. The **Albums Workflow** coordinator delegates implementation to **Albums Coder**, requests an independent read-only review from **Albums Reviewer**, and then asks **Albums Tester** to run the relevant checks. Review findings or change-related test failures are sent back to the coder before the workflow completes.

The shared agent definitions and prompt are in `.github/agents/` and `.github/prompts/`. You can also select **Albums Workflow** directly from the agent picker.

## Database migrations

Database migrations are deployment operations and are not run when application replicas start. Run the migration command once, before starting or rolling out a new application version:

```powershell
dotnet run -- --migrate-database
```

The command applies pending migrations and exits. Configure the same `ConnectionStrings__AlbumsDb` value as the application, and do not run it concurrently with another migration job or application rollout. Normal application startup does not modify the database schema.

When deploying the container image, run the migration command in a one-off job or deployment step against the published database. For example:

```powershell
docker run --rm `
  --entrypoint dotnet `
  --env ConnectionStrings__AlbumsDb="<production connection string>" `
  ghcr.io/<owner>/<repository>:<version> `
  AlbumsWebApp.dll --migrate-database
```

Use the same image version as the application. The migration job must complete successfully before the new application revision is released.

```powershell
dotnet ef migrations add MigrationName
dotnet ef database update
```

To reset local data and restore the two seeded albums:

```powershell
docker compose down --volumes
docker compose up -d
```
