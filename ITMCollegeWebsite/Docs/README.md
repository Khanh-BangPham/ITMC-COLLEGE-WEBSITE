## ITM College Website - Product Scope

### User Stories

- Guest
  - As a visitor, I want to see Home hero, events, achievements, and new courses so I can learn about the college.
  - As a visitor, I want to browse courses (duration, fee, subjects) so I can compare programs.
  - As a visitor, I want to explore departments and faculty to evaluate academic strengths.
  - As a visitor, I want to view facilities to understand campus life.
  - As a visitor, I want to view merit list and export it to share.
  - As a visitor, I want to contact the college via a form and maps.
  - As a visitor, I want to submit feedback and get an AI-analyzed response quality.
  - As an applicant, I want to check admission status via passcode email for privacy.

- Student (Applicant → Enrolled)
  - As an applicant, I want to fill online admission form and upload documents.
  - As an applicant, I want to receive a confirmation with my StudentID.
  - As an applicant, I want to check my status via email passcode.
  - As an accepted student, I want to choose optional subjects and pay tuition via PayPal.
  - As an enrolled student, I want to get login credentials and a timetable in PDF/ICS.
  - As a student, I want to view my dashboard: timetable, subjects, payments, merit list, notifications, and feedback.

- Admin
  - As an admin, I want a dashboard with KPIs for admissions, payments, and feedback summary.
  - As an admin, I want to review applications and set statuses (Accept/Reject/Need-Info).
  - As an admin, I want to monitor PayPal transactions and manage refunds/cancel.
  - As an admin, I want to manage courses, departments, faculty, classes, and content.
  - As an admin, I want reports and exports (PDF/Excel) for admissions, enrolled, merit, payments.

### Use Cases

- Admission Submission
  - Trigger: Applicant submits form
  - Flow: Validate → Save → Generate StudentID → Status=Waiting → Email confirmation

- Status Check via OTP
  - Trigger: Applicant enters StudentID → request passcode
  - Flow: Generate OTP hash (expire in 5 min) → Email → Verify OTP → Show status

- Payment
  - Trigger: Accepted student selects subjects → Checkout
  - Flow: Create PayPal order → Approve → Webhook validates signature → Update Payment, set Admission=Enrolled

- Enrollment
  - Trigger: Payment completed
  - Flow: Auto-assign class/teacher → Generate timetable → Create student user → Email success with PDF/ICS

### Mermaid Diagrams

Admission Flow
```mermaid
flowchart TD
  A[Open Admission Form] --> B[Validate + Save]
  B --> C[Generate StudentID]
  C --> D[Status=Waiting]
  D --> E[Send Confirmation Email]
```

Status Check with Email Passcode
```mermaid
sequenceDiagram
  participant S as Student
  participant API as StatusController
  participant Mail as EmailService
  S->>API: Request Passcode(StudentID)
  API->>API: Generate OTP hash (5m expiry)
  API->>Mail: Send Passcode Email
  S->>API: Verify(StudentID, Passcode)
  API->>API: Verify hash + expiry
  API-->>S: Show Status
```

Payment Flow
```mermaid
sequenceDiagram
  participant Stu as Student
  participant Pay as PayPal
  participant App as PaymentController
  Stu->>App: Create Order
  App->>Pay: Create/Approve Link
  Stu->>Pay: Approve
  Pay-->>App: Webhook(CAPTURE_COMPLETED)
  App->>App: Verify Signature
  App->>DB: Save Payment=Completed
  App->>DB: Admission=Enrolled
```

Enrollment → Student Account Creation
```mermaid
flowchart LR
  A[Payment Completed] --> B[Assign Class & Teacher]
  B --> C[Generate Timetable]
  C --> D[Create Student Account]
  D --> E[Send Email (Login + PDF/ICS)]
```

Auto Class Assignment
```mermaid
flowchart TD
  A[Find Course Classes] --> B{Has Capacity?}
  B -- Yes --> C[Assign Student]
  B -- No --> D[Create/Select Next Class]
  D --> C
```

Email Workflow (AI integration)
```mermaid
sequenceDiagram
  participant Sys as System
  participant AI as OpenAI
  participant Mail as SMTP
  Sys->>AI: Draft Acceptance/Enrollment
  AI-->>Sys: Personalized Text
  Sys->>Mail: Send Email
```

Student Login Flow
```mermaid
flowchart TD
  A[Have Account] -->|Yes| B[Login]
  A -->|No| C[Reset via Email]
  B --> D[Dashboard]
```

Admin Dashboard
```mermaid
flowchart TD
  A[Admissions] --> B[KPIs]
  A --> C[Payments]
  A --> D[Feedback]
  A --> E[Content]
  A --> F[Reports]
```

### EF Core Schema (High-Level)

- Users(Admin, Student), Admissions(OTP hash/expiry)
- Academics: Departments, Courses, Subjects, Faculty, ClassSections, TimetableEntries
- Payments, PayPalTransaction
- Feedback, FeedbackAnalysis
- Content: Events, Achievements, Facilities
- MeritList, EmailLog

### Security & Audit

- Passwords hashed (BCrypt)
- OTP hashed with expiry
- Verify PayPal webhook signature
- Rate-limit status check endpoints
- Audit fields: CreatedAtUtc, UpdatedAtUtc; Concurrency: RowVersion


