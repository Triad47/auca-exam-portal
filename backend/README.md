# Backend

The four .NET application projects live in `src`. Their unit and HTTP integration tests live in `tests`, and the assessment scripts in `tests/security`. The docs and the database script are in `docs` and `database`. The Next.js application lives separately in `frontend`.

Run commands from this `backend` folder so the solution, SDK, package versions and build settings are used:

```powershell
dotnet build --configuration Release
dotnet test --configuration Release --no-build
dotnet run --project src/AucaExamPortal.Web --no-launch-profile -- --urls http://127.0.0.1:5100 --environment Development
```

The main setup guide is the [project README](../.github/README.md). The host owns authentication, authorization, database access, examination rules and SignalR. It also serves the retained Razor workflows and design assets until their replacements are migrated. The original user secrets identifier is unchanged.

See [migration setup](docs/next-migration.md), [deployment](docs/deployment.md) and [security assessment](docs/security-assessment.md). Moving a deployed application's physical content root can change its default Data Protection discriminator. Preserve the configured key ring and discriminator before moving a live host; this repository reorganization does not migrate production key storage.
