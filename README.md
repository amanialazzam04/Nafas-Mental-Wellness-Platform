<p align="center"><img src="Nafas/wwwroot/homepage/assets/nafas-logo-transparent.png" width="100" alt="Nafas logo"></p>

<h1 align="center">Nafas — Mental Wellness Platform</h1>

<p align="center">A bilingual, consent-aware wellness and professional-support platform built as a graduation project.</p>

<p align="center">
<img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
<img alt="ASP.NET Core MVC" src="https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4?logo=dotnet&logoColor=white">
<img alt="SQL Server" src="https://img.shields.io/badge/SQL_Server-Database_First-CC2927?logo=microsoftsqlserver&logoColor=white">
<img alt="C#" src="https://img.shields.io/badge/C%23-Backend-239120?logo=csharp&logoColor=white">
<img alt="JavaScript" src="https://img.shields.io/badge/JavaScript-Frontend-F7DF1E?logo=javascript&logoColor=black">
</p>

## Overview

Nafas brings personal wellbeing tools, family support, therapist workflows and administrative review into one Arabic/English MVC application. The project is designed for a controlled local demonstration. It is not a clinically validated or production-certified service.

### Problem and proposed solution

People may need a clear way to track wellbeing, find professional support and coordinate with family while retaining control of private information. Nafas combines these journeys with role-based access, explicit sharing and traceable workflow decisions.

### Vision and objectives

- Make wellbeing resources accessible in Arabic and English, including RTL and LTR layouts.
- Support private self-reflection and optional, locally processed AI assistance.
- Coordinate consultations and group participation with consent and eligibility checks.
- Give professionals and administrators clear review and financial workflows.

### Audience

Personal users, family supporters, therapists, authorized administrators and restricted safety reviewers.

## Features

| Area | Implemented workflows |
|---|---|
| Personal Portal | Mood tracking, private journals, wellness activities, AI support, journal reflection, therapist discovery, sessions, profile and subscriptions |
| Family & Support | Connection invitations, scoped sharing, learning progress, practice conversations, caregiver wellbeing, guidance and consultations |
| Therapist Portal | Professional application, profile, pricing proposals, availability, requests, clients, clinical notes, sessions, groups and earnings |
| Admin Portal | Account and application review, pricing, appointments, finance, reports, content, permissions and audit views |
| AI & Nafas Guide | Consent-gated local Qwen3 assistance, journal reflection, family guidance and role-aware navigation/knowledge support |
| Safety | Independent crisis guidance, authorized human review and scoped follow-up; no automatic external emergency notification |
| Consultations | Individual and family requests, decisions, scheduling, eligibility checks, LiveKit rooms and group participation |
| Finance | Subscription plans, free trial, simulated payments, historical price/commission snapshots, refunds and eligible settlements |

**Demo Payment is simulated.** No real payment gateway, bank transfer or payout is integrated by this project.

## Screenshots

Historical screenshots from the local demonstration. Names and data shown in the Family screenshot are explicitly synthetic.

![Homepage](docs/screenshots/Homepage.jpg)

![Family dashboard](docs/screenshots/Family.png)

![Nafas Guide](docs/screenshots/Guide.jpg)

## Technology and architecture

- ASP.NET Core MVC, C#, Razor, HTML, CSS and JavaScript.
- Entity Framework Core Database First with SQL Server.
- Ollama with the approved local Qwen3 model for optional gated inference.
- LiveKit for media rooms and signed webhook events; Caddy for local TLS proxying.

Controllers handle requests and authorization, services coordinate domain operations, and the EF Core context maps the existing SQL schema. Razor renders the role-specific interfaces.

[System architecture](docs/diagrams/System-Architecture.md) · [Database ERD](docs/diagrams/Database-ERD.md) · [Use cases](docs/diagrams/Use-Case-Diagram.md) · [Business model](docs/diagrams/Business-Model-Canvas.md)

## Security and privacy

Cookie authentication, server-side role and permission checks, ownership validation, anti-forgery protection, separate consent records and audit history protect sensitive workflows. Family connections do not automatically grant access to private journals, AI chats or clinical notes. AI processing is gated by consent and eligibility. Crisis guidance remains available independently of the model. Rule-based detection cannot recognize every possible expression.

## Local setup

### Prerequisites

- .NET 10 SDK and SQL Server with an authorized, schema-compatible database.
- For optional demonstrations, locally configured Ollama/Qwen3, LiveKit and Caddy.
- Windows is the documented demonstration environment.

### Build

```bash
dotnet restore Nafas.sln
dotnet build Nafas.sln -c Debug
dotnet build Nafas.sln -c Release
```

### Configure and run

Copy `Nafas/appsettings.example.json` to `Nafas/appsettings.NafasDemo.json` locally and replace its placeholders with your own authorized isolated demo configuration. This local file is ignored by Git. Never commit credentials, signing secrets or database backups. The demo guard checks the database identity and trusted purpose marker; it will reject an unapproved target. The schema must already exist. No database or private records are distributed.

Set `ASPNETCORE_ENVIRONMENT=NafasDemo` in your local shell, then run:

```bash
dotnet run --project Nafas/Nafas.csproj --no-launch-profile --urls https://localhost:7277
```

Configure optional local AI and media only after provisioning their approved local services and matching secrets privately. The example disables them by default. The original private machine-specific launcher and runtime binaries are intentionally excluded. See [configuration notes](docs/documentation/Configuration.md) for the local service boundaries.

## Graduation materials

- [Graduation presentation — PowerPoint](docs/presentation/Nafas_Graduation_Presentation.pptx)
- [English project documentation — Word](docs/documentation/Nafas_Project_Documentation_EN.docx)
- [Diagrams](docs/diagrams/)
- [Screenshot gallery](docs/screenshots/)

## Known limitations

This is a local graduation demonstration. Clinical validation, production security and operational readiness require independent review. AI responses can vary. Live media requires eligible sessions, browser permissions and working local services. Financial outcomes are simulated. The repository contains no live database, model weights, private files or runtime secrets.

## Future enhancements

Independent professional safety validation, production-grade operational security, and an independently approved payment-provider integration would require additional work.

## Developer

GitHub: [amanialazzam04](https://github.com/amanialazzam04)


> The published PowerPoint copy has limited privacy redactions in embedded screenshots. The original presentation remains unchanged. Office PDF conversion was unavailable because the files opened in Protected View.
