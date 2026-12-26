# System architecture

```mermaid
flowchart LR
  U[Personal / Family / Therapist / Admin] --> V[Razor views and JavaScript]
  V --> C[ASP.NET Core MVC controllers]
  C --> A[Authentication, authorization and consent]
  A --> S[Domain operations]
  S --> D[EF Core Database First]
  D --> Q[(SQL Server)]
  S --> O[Ollama / Qwen3]
  S --> L[LiveKit]
  L --> W[Signed webhook]
  W --> C
  B[Caddy local TLS proxy] --> L
```

The application uses one MVC host. AI requests are subject to consent and safety gates. Media room state and consultation completion are separate. The signed webhook is checked before attendance processing.

