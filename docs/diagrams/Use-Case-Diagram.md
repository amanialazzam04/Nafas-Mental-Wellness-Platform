# Use-Case-Diagram

```mermaid
flowchart LR
  P[Personal] --> A((Mood and journal))
  P --> B((AI support with consent))
  P --> C((Request consultation or group))
  P --> D((Family sharing decisions))
  F[Family] --> E((Family learning and practice))
  F --> D
  F --> C
  T[Therapist] --> H((Review requests and availability))
  T --> I((Complete eligible services))
  T --> J((View earnings))
  A1[Admin] --> K((Review applications and prices))
  A1 --> L((Financial review and reports))
  S[Safety Admin] --> M((Review authorized safety alerts))
  C --> H
  H --> K
  I --> L
  B --> M
  M --> N((Authorized follow-up))


```
