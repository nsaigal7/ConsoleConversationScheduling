# SchedulingConversation

A .NET 9 console application that simulates the Parlance new-patient scheduling IVR conversation. It walks through the full 10-step call flow against a live backend API, making real HTTP calls at each step.

## Build & Run

```bash
# Build
C:/Users/nsaigal/.dotnet/dotnet.exe build

# Run with defaults (localhost)
C:/Users/nsaigal/.dotnet/dotnet.exe run

# Run against dev FHIR backend
SCHEDULING_API_BASE_URL=http://localhost:5019 \
SCHEDULING_APP_GUID=71da0eda-b3a4-4cd3-8796-a0cf980f8af6 \
SCHEDULING_SPECIALTY_ID=sp-ortho \
SCHEDULING_LOCATION_ID=loc-main \
C:/Users/nsaigal/.dotnet/dotnet.exe run
```

Use the .NET 9 SDK at `C:/Users/nsaigal/.dotnet/dotnet.exe` — the system default at `C:/Program Files/dotnet/dotnet.exe` is .NET 8 and will fail with NETSDK1045.

## Configuration

All configuration is via environment variables. Defaults are hardcoded in `Program.cs`:

| Variable | Default | Description |
|---|---|---|
| `SCHEDULING_API_BASE_URL` | `http://localhost:5019` | Base URL of the health integrations API |
| `SCHEDULING_APP_GUID` | `71da0eda-b3a4-4cd3-8796-a0cf980f8af6` | Tenant applicationGuid |
| `SCHEDULING_SPECIALTY_ID` | `sp-ortho` | Specialty to schedule for |
| `SCHEDULING_LOCATION_ID` | `loc-main` | Preferred location |

## Project Structure

| File | Purpose |
|---|---|
| `Program.cs` | Entry point — reads env vars, wires `HttpClient`, runs the conversation |
| `SchedulingConversation.cs` | Orchestrates Steps 1–10; returns `false` on any agent hand-off |
| `ApiClient.cs` | One method per API endpoint; all HTTP calls go through here |
| `Models.cs` | Request/response records + `CallSession` (carries context across steps) |
| `ConversationUI.cs` | Console rendering — colored output for IVR, API calls, errors, hand-offs |

## Conversation Flow

Each `StepN_` method in `SchedulingConversation.cs` maps directly to a step in `SCHEDULING_API_FLOW.md` in the health-integrations-api project:

```
Greeting
  → Step 1: Patient lookup        GET  /Patient?phone=
      └─ Not found → Step 2: Consent + Create
  → Step 3: Intake                POST /Patient/{id}/Intake
  → Step 4: Coverage check        GET  /Patient/{id}/Coverage?specialtyId=
  → Step 5: Specialty check       GET  /Specialty/{id}
      └─ Requires referral → Step 6: Referral lookup  GET /Patient/{id}/Referrals
  → Step 7: Slot search           GET  /Slot?specialtyId=&locationId=&startDate=&endDate=&limit=3
  → Step 8: Book appointment      POST /Appointment
  → Step 9: Create encounter      POST /Encounter         (non-blocking failure)
  → Step 10: Send confirmation    POST /Notification      (non-blocking failure)
  → Farewell / Disconnect
```

Any step returning `false` triggers an agent hand-off and ends the call. Steps 9 and 10 catch their own exceptions and never block the call from completing.

## Console Color Scheme

| Color | Meaning |
|---|---|
| Cyan | IVR speech |
| White | Caller prompts / input |
| Dark gray | API call being made |
| Dark green | Successful API result |
| Yellow | Agent hand-off / transfer |
| Red | Error |

## Dev Data (FHIR server: https://app-parlance-fhir-dev.azurewebsites.net)

Test patient ready to run the full flow end-to-end:

- **Patient:** Pamela Gino — ID `eb327f89-6860-4149-ba02-be4aa841ed9c`, phone `905-813-2630`
- **Coverage:** Active for `sp-ortho` (BCBS PPO Gold, $40 copay), `sp-cardio` (Aetna HMO Select, $55), `sp-neuro` (UHC Choice Plus, $60)
- **Referral:** Active Orthopedics referral from Dr. Sarah Carter, expires 2026-10-01 — ID `d07f4912-df95-48ca-8094-6f339c399414`

### Specialties (HealthcareService)

| ID | Name | Requires Referral |
|---|---|---|
| `sp-ortho` | Orthopedics | Yes |
| `sp-cardio` | Cardiology | Yes |
| `sp-neuro` | Neurology | No |

### Providers & Schedules

| Schedule ID | Provider | Location | Specialty |
|---|---|---|---|
| `sched-patel` | Dr. Ravi Patel (`prac-patel`) | Parlance Medical Services (`790cb24c...`) | sp-ortho |
| `sched-nguyen` | Dr. Lisa Nguyen (`prac-nguyen`) | Westside Health Center (`loc-west`) | sp-ortho |
| `sched-okafor` | Dr. James Okafor (`prac-okafor`) | Parlance Medical Services | sp-cardio |
| `sched-mehta` | Dr. Priya Mehta (`prac-mehta`) | Parlance Medical Services | sp-neuro |

### Available Slots

| Provider | Date | Time |
|---|---|---|
| Dr. Patel | 2026-05-19 | 09:00–09:30 |
| Dr. Patel | 2026-05-21 | 14:00–14:30 |
| Dr. Patel | 2026-05-26 | 11:00–11:30 |
| Dr. Nguyen | 2026-05-20 | 10:00–10:30 |
| Dr. Nguyen | 2026-05-22 | 15:00–15:30 |
| Dr. Nguyen | 2026-05-27 | 09:30–10:00 |
| Dr. Okafor | 2026-05-19 | 13:00–13:30 |
| Dr. Okafor | 2026-05-22 | 09:00–09:30 |
| Dr. Okafor | 2026-05-28 | 14:30–15:00 |
| Dr. Mehta | 2026-05-20 | 11:00–11:30 |
| Dr. Mehta | 2026-05-23 | 10:00–10:30 |
| Dr. Mehta | 2026-05-27 | 15:30–16:00 |