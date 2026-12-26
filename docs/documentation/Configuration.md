# Local configuration

The repository contains no database backup or private runtime configuration. The application requires a connection string and a compatible SQL Server schema. Configuration can be supplied through environment variables or a locally ignored `appsettings.NafasDemo.json`.

For the therapist demonstration sandbox, the existing guard requires the local default SQL Server instance, the approved demo database name, Windows integrated authentication, encrypted connection settings, the application name `NafasTherapistDemo`, and the server-controlled purpose marker. Replace the example placeholders with values authorized for your own isolated environment. Do not point demo mode at an operational database.

Optional Ollama processing is restricted by the existing local model and consent checks. LiveKit requires its own private signing credentials, matching server configuration and the local Caddy proxy. Configure these locally, never in tracked files. The example intentionally leaves optional AI and media disabled. The private Windows launcher and service binaries from the original demonstration environment are not included.

Use `NafasDemo` only with an authorized isolated database. The application rejects inconsistent demo settings. No real payments are processed in demo mode.

