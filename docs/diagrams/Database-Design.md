# Database design

The SQL Server database is mapped with Entity Framework Core Database First. The ERD describes the schema structure, without user rows or database backups.

- [Full ERD](Database-ERD.md)
- [Mermaid source](Actual-Database-ERD.mmd)

Users and roles anchor account identity. Consultation requests connect beneficiaries and therapists to proposals and sessions. Payments link to subscription, consultation or group participation targets. Family connection and consent history records govern shared summaries. Media rooms and attendance events support LiveKit. Safety alerts and reviews are subject to separate permissions.

The diagram is a structural overview. Consult the database constraints for exact optionality and composite keys.

