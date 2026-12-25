# 🚀 Ashkan Accounting

### Enterprise Accounting & Financial Operations Platform

<p align="center">
  <strong>Building modern financial software through clean architecture, secure workflows and scalable engineering.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/React-19-61DAFB?style=for-the-badge&logo=react&logoColor=black" />
  <img src="https://img.shields.io/badge/TypeScript-5.8-3178C6?style=for-the-badge&logo=typescript&logoColor=white" />
  <img src="https://img.shields.io/badge/ASP.NET%20Core-C%23-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
  <img src="https://img.shields.io/badge/SQL%20Server-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white" />
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Architecture-Modular-blue?style=flat-square" />
  <img src="https://img.shields.io/badge/Reporting-Stimulsoft-2D6A4F?style=flat-square" />
  <img src="https://img.shields.io/badge/Localization-FA%20%7C%20EN-purple?style=flat-square" />
  <img src="https://img.shields.io/badge/Status-Active%20Development-orange?style=flat-square" />
</p>

---

## 💡 About the Project

**Ashkan Accounting** is a modular, full-stack enterprise accounting and financial operations platform developed using modern Microsoft and web technologies.

The platform aims to bring accounting, financial management, business operations, workflow automation, security governance and reporting into one integrated environment.

More than a traditional accounting application, this project is an exploration of real-world enterprise software engineering challenges:

- Designing maintainable business applications.
- Implementing financial workflows and accounting foundations.
- Building secure multi-company application environments.
- Developing reliable background processing.
- Creating auditable business operations.
- Integrating enterprise reporting infrastructure.
- Delivering bilingual and responsive user experiences.

**Engineering focus:** Maintainability · Security · Modularity · Financial Integrity · Reliability

---

## ✨ Key Features

### 💰 Financial Management

- Double-entry accounting foundations.
- Chart of accounts and journal entry workflows.
- General ledger foundations.
- Accounts receivable and payable.
- Sales and purchase invoicing.
- Treasury and cash management.
- Bank reconciliation.
- Foreign currency accounting foundations.
- Cash flow forecasting.

### 🏢 Enterprise Business Operations

- Company and branch management.
- Fiscal year management.
- Inventory and warehouse operations.
- Fixed asset management.
- Depreciation management.
- Budgeting and cost control.
- Project and cost accounting foundations.
- Employee and payroll management.

### ⚙️ Workflow Automation

- Multi-step approval workflows.
- Role-based approval policies.
- Workflow notifications.
- Scheduled automation.
- Durable background jobs.
- Transactional outbox patterns.
- Retry and dead-letter handling.
- Webhook integration foundations.

### 🛡️ Security & Governance

- JWT-based authentication foundations.
- TOTP multi-factor authentication.
- Session inventory and revocation.
- Login risk intelligence.
- Company-level access policies.
- IP-based access restrictions.
- Security event detection.
- Security incident management.
- Incident SLA monitoring and escalation.
- Privacy request management.
- Data retention and anonymization workflows.

### 📊 Enterprise Reporting

Powered by **Stimulsoft Reports integration foundations**.

- Financial reporting foundations.
- Operational reporting.
- Workflow audit reports.
- Security compliance reports.
- Incident management reports.
- Email delivery analytics.

> Note: Starter `.mrt` templates may require data-source configuration, field binding and final design work in Stimulsoft Designer.

---

## 🧰 Technology Stack

| Layer | Technologies |
|---|---|
| Frontend | React, TypeScript, Vite |
| Backend | C#, ASP.NET Core Web API |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Authentication | JWT, TOTP MFA |
| Reporting | Stimulsoft Reports |
| API Architecture | RESTful APIs |
| Background Processing | ASP.NET Core Hosted Services |
| Frontend UI | Responsive, feature-oriented components |

---

## 🏗️ Architecture Overview

The application follows a separated frontend/backend architecture.

```text
                    ASHKAN ACCOUNTING
                           |
              +------------+------------+
              |                         |
         FRONTEND                   BACKEND
              |                         |
       React + TypeScript          ASP.NET Core
              |                         |
       Feature Modules             REST API
              |                         |
       Responsive UI              Domain Logic
              |                         |
              +------------+------------+
                           |
                      SQL SERVER
                           |
                +----------+----------+
                |          |          |
             Finance    Security   Workflows
                |          |          |
                +----------+----------+
                           |
                    STIMULSOFT REPORTS
```

### Engineering Approach

- Separation of concerns.
- Feature-oriented frontend organization.
- Domain-focused backend components.
- Company-scoped data access.
- Explicit authorization boundaries.
- Auditable business operations.
- Background job processing.
- Incremental database evolution.

---

## 🌍 Internationalization

Designed for Persian and English users.

| Capability | Persian | English |
|---|---|---|
| Interface | فارسی | English |
| Layout direction | RTL | LTR |
| Date presentation | Jalali | Gregorian |
| Responsive design | Supported | Supported |

The localization approach is intended to provide a consistent experience across languages and interface directions.

---

## 🔐 Security Engineering

Security is treated as an important architectural concern rather than an afterthought.

Implemented security-related foundations include:

- Multi-factor authentication.
- Session management.
- Login intelligence.
- Access governance.
- Security incident tracking.
- Incident response activity history.
- Configurable SLA monitoring.
- Privacy governance workflows.

Security controls still require deployment hardening, integration validation and independent assessment before production use.

---

## 📁 Repository Structure

```text
ashkan-accounting/
│
├── frontend/
│   └── src/
│       ├── features/
│       ├── components/
│       ├── data/
│       └── ...
│
├── backend/
│   ├── src/
│   │   └── Ashkan.Accounting.Api/
│   ├── database/
│   └── reports/
│
├── docs/
│
└── README.md
```

---

## 🚀 Getting Started

### Prerequisites

- .NET SDK compatible with the backend project.
- Node.js and npm.
- Microsoft SQL Server.
- Visual Studio or another compatible .NET development environment.
- Stimulsoft Designer for report customization.

### Clone the Repository

```bash
git clone https://github.com/YOUR_USERNAME/ashkan-accounting.git

cd ashkan-accounting
```

### Start the Frontend

```bash
cd frontend

npm install

npm run dev
```

Configure the API endpoint using the frontend environment configuration, including `VITE_API_URL`.

### Start the Backend

```bash
dotnet restore backend/src/Ashkan.Accounting.Api/Ashkan.Accounting.Api.csproj

dotnet run --project backend/src/Ashkan.Accounting.Api/Ashkan.Accounting.Api.csproj
```

Configure SQL Server connection strings and development secrets before running the API.

### Database Setup

Database scripts are maintained in:

```text
backend/database/
```

Review the project documentation and execute scripts in their documented phase order against a backed-up development database.

---

## 🧪 Quality & Engineering Standards

The project emphasizes:

- Clean Code principles.
- Maintainable architecture.
- Explicit validation.
- Secure configuration management.
- Database integrity.
- Idempotent processing where applicable.
- Auditability.
- Responsive user experience.
- Technical documentation.

Build, integration and deployment status should be verified against the specific release rather than inferred from the presence of source code.

---

## 🗺️ Development Roadmap

The project is under active development.

| Area | Direction |
|---|---|
| Accounting | Complete end-to-end financial workflows |
| Reporting | Expand Stimulsoft reporting and data binding |
| Security | Strengthen incident response and operational controls |
| Automation | Improve distributed worker reliability |
| Testing | Expand unit and integration test coverage |
| DevOps | Improve CI/CD and deployment automation |
| Observability | Add operational monitoring and diagnostics |
| UX | Refine accessibility and responsive experiences |

---

## 📚 Documentation

Technical documentation and implementation notes:

```text
docs/
```

Database scripts:

```text
backend/database/
```

Stimulsoft report templates:

```text
backend/reports/
```

---

## 🤝 Contributing

Technical feedback and contributions are welcome.

Before submitting a pull request:

1. Review the existing architecture.
2. Keep changes focused and maintainable.
3. Include tests where practical.
4. Document API and database changes.
5. Never commit credentials, secrets or production data.

---

## 📌 Project Status

**Active Development**

Ashkan Accounting is an evolving engineering project. Some capabilities are implemented as foundations or workflow prototypes, and additional integration, testing and hardening are required.

It should not be considered a certified or production-ready accounting system without appropriate validation.

---

## 📄 License

No open-source license has been specified yet. All rights remain reserved unless a license is added to this repository.

---

## 👨‍💻 Project

**Ashkan Accounting**  
Enterprise Software Engineering Portfolio Project

<p align="center">
  <strong>Designed for financial integrity. Built with engineering discipline.</strong>
</p>

<p align="center">
  <sub>React · TypeScript · ASP.NET Core · SQL Server · Stimulsoft</sub>
</p>
