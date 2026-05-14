namespace SchedulingConversation;

/// <summary>
/// Orchestrates the full new-patient scheduling conversation.
/// Each method corresponds to a step in SCHEDULING_API_FLOW.md.
/// Returns false if the call should be transferred to a live agent.
/// </summary>
public class SchedulingConversation
{
    private readonly ApiClient _api;
    private readonly CallSession _session;

    public SchedulingConversation(ApiClient api, CallSession session)
    {
        _api = api;
        _session = session;
    }

    public async Task<bool> RunAsync()
    {
        Greeting();

        if (!await Step1_PatientLookup()) return false;
        if (!await Step3_Intake()) return false;
        if (!await Step4_Coverage()) return false;
        if (!await Step5_SpecialtyReferralCheck()) return false;
        if (!await Step7_SlotSearch()) return false;
        if (!await Step8_BookAppointment()) return false;
        await Step9_CreateEncounter();
        await Step10_SendConfirmation();

        Farewell();
        return true;
    }

    // ── Greeting ─────────────────────────────────────────────────────────────

    private static void Greeting()
    {
        ConversationUI.Separator();
        ConversationUI.Ivr("Thank you for calling. To schedule a new patient appointment, I'll need a few details.");
    }

    // ── Step 1 — Patient Lookup ───────────────────────────────────────────────

    private async Task<bool> Step1_PatientLookup()
    {
        ConversationUI.Separator();
        ConversationUI.Ivr("Let me look up your information. Please confirm your full name.");
        var name = ConversationUI.Prompt("Full name");

        ConversationUI.Ivr("And your date of birth in YYYY-MM-DD format?");
        var dob = ConversationUI.Prompt("Date of birth");

        ConversationUI.Ivr("And the best phone number on file?");
        var phone = ConversationUI.Prompt("Phone number");

        ConversationUI.ApiCall($"GET /Patient?phone={phone}");

        List<PatientResult>? patients;
        try { patients = await _api.LookupPatient(phone); }
        catch (Exception ex)
        {
            ConversationUI.Error($"Patient lookup failed: {ex.Message}");
            ConversationUI.HandOff("system error during patient lookup");
            return false;
        }

        if (patients == null)
        {
            // 206 — too many matches
            ConversationUI.HandOff("multiple records match your information — an agent will verify your identity");
            return false;
        }

        if (patients.Count == 0)
        {
            ConversationUI.ApiResult("No existing record found — collecting consent and creating new patient record.");
            return await Step2_ConsentAndCreate(name, dob, phone);
        }

        var patient = patients[0];
        _session.PatientId = patient.Id;
        _session.PatientName = patient.Name;
        ConversationUI.ApiResult($"Found: {patient.Name} (ID: {patient.Id})");
        ConversationUI.Ivr($"I found your record, {patient.Name}. Let's continue.");
        return true;
    }

    // ── Step 2 — Consent + Create ─────────────────────────────────────────────

    private async Task<bool> Step2_ConsentAndCreate(string name, string dob, string phone)
    {
        ConversationUI.Separator();
        ConversationUI.Ivr("Before I create your record, I need your consent to collect and use your health information for treatment purposes.");
        bool consented = ConversationUI.YesNo("Do you consent?");
        if (!consented)
        {
            ConversationUI.HandOff("patient did not consent — cannot proceed");
            return false;
        }

        // Split name into first/last best-effort
        var parts = name.Trim().Split(' ', 2);
        var firstName = parts[0];
        var lastName = parts.Length > 1 ? parts[1] : string.Empty;
        var provisionalId = $"provisional-{Guid.NewGuid():N}";

        ConversationUI.ApiCall($"POST /Patient/{provisionalId}/Consents");
        try
        {
            var consentReq = new ConsentRequest("treatment", DateTimeOffset.UtcNow.ToString("o"), "phone");
            var consentResp = await _api.RecordConsent(provisionalId, consentReq);
            ConversationUI.ApiResult($"Consent recorded (ID: {consentResp?.ConsentId}, status: {consentResp?.Status})");
        }
        catch (Exception ex)
        {
            ConversationUI.Error($"Consent recording failed: {ex.Message}");
            ConversationUI.HandOff("system error during consent recording");
            return false;
        }

        ConversationUI.ApiCall("POST /Patient");
        CreatePatientResponse? created;
        try
        {
            var createReq = new CreatePatientRequest(firstName, lastName, dob, phone);
            created = await _api.CreatePatient(createReq);
        }
        catch (Exception ex)
        {
            ConversationUI.Error($"Patient creation failed: {ex.Message}");
            ConversationUI.HandOff("system error during patient creation");
            return false;
        }

        _session.PatientId = created!.PatientId;
        _session.PatientName = name;
        ConversationUI.ApiResult($"Patient created (ID: {created.PatientId})");
        ConversationUI.Ivr($"Thank you, {firstName}. Your record has been created.");
        return true;
    }

    // ── Step 3 — Intake ───────────────────────────────────────────────────────

    private async Task<bool> Step3_Intake()
    {
        ConversationUI.Separator();
        ConversationUI.Ivr("Now I have a few questions about your visit.");

        ConversationUI.Ivr("What is the primary reason for your visit today?");
        var reason = ConversationUI.Prompt("Reason for visit");
        _session.ReasonForVisit = reason;

        int urgencyChoice = ConversationUI.Menu(
            "How urgent is your need?",
            ["Routine — within the next few weeks", "Soon — within the next few days", "Urgent — as soon as possible"]);
        var urgencyLevel = urgencyChoice switch { 0 => "routine", 1 => "soon", _ => "urgent" };

        ConversationUI.Ivr("Have you received care for this condition before? If so, briefly describe (or press Enter to skip).");
        var priorCare = ConversationUI.Prompt("Prior care history");

        ConversationUI.ApiCall($"POST /Patient/{_session.PatientId}/Intake");
        IntakeResponse? intake;
        try
        {
            intake = await _api.RecordIntake(_session.PatientId!, new IntakeRequest(reason, urgencyLevel, priorCare));
        }
        catch (Exception ex)
        {
            ConversationUI.Error($"Intake recording failed: {ex.Message}");
            ConversationUI.HandOff("system error during intake");
            return false;
        }

        _session.IntakeId = intake!.IntakeId;
        ConversationUI.ApiResult($"Intake recorded (ID: {intake.IntakeId})");
        return true;
    }

    // ── Step 4 — Insurance Eligibility ────────────────────────────────────────

    private async Task<bool> Step4_Coverage()
    {
        ConversationUI.Separator();
        ConversationUI.Ivr("Let me verify your insurance coverage.");
        ConversationUI.ApiCall($"GET /Patient/{_session.PatientId}/Coverage?specialtyId={_session.SpecialtyId}");

        CoverageResponse? coverage;
        try { coverage = await _api.GetCoverage(_session.PatientId!, _session.SpecialtyId!); }
        catch (Exception ex)
        {
            ConversationUI.Error($"Coverage check failed: {ex.Message}");
            ConversationUI.HandOff("system error during eligibility check");
            return false;
        }

        if (coverage == null)
        {
            ConversationUI.HandOff("no coverage record found — an agent will assist you");
            return false;
        }

        if (!coverage.Eligible)
        {
            ConversationUI.HandOff("your coverage is not active for this specialty — an agent will assist you");
            return false;
        }

        var copayStr = coverage.Copay.HasValue ? $"${coverage.Copay:0.00} copay" : "copay not available";
        ConversationUI.ApiResult($"Eligible — {coverage.PayerName}, {coverage.PlanName}, {copayStr}");
        ConversationUI.Ivr($"Great news — your {coverage.PlanName} plan with {coverage.PayerName} is active for this visit.");
        return true;
    }

    // ── Step 5 — Specialty / Referral Requirement ─────────────────────────────

    private async Task<bool> Step5_SpecialtyReferralCheck()
    {
        ConversationUI.Separator();
        ConversationUI.ApiCall($"GET /Specialty/{_session.SpecialtyId}");

        SpecialtyResponse? specialty;
        try { specialty = await _api.GetSpecialty(_session.SpecialtyId!); }
        catch (Exception ex)
        {
            ConversationUI.Error($"Specialty lookup failed: {ex.Message}");
            ConversationUI.HandOff("system error during specialty check");
            return false;
        }

        if (specialty == null)
        {
            ConversationUI.HandOff("specialty not found — an agent will assist you");
            return false;
        }

        ConversationUI.ApiResult($"Specialty: {specialty.Name}, requires referral: {specialty.RequiresReferral}");

        if (!specialty.RequiresReferral)
        {
            ConversationUI.Ivr("No referral is required for this specialty. Let's find you an appointment.");
            return true;
        }

        ConversationUI.Ivr($"A referral is required for {specialty.Name}. Let me check if you have one on file.");
        return await Step6_ReferralLookup();
    }

    // ── Step 6 — Referral Lookup ──────────────────────────────────────────────

    private async Task<bool> Step6_ReferralLookup()
    {
        ConversationUI.ApiCall($"GET /Patient/{_session.PatientId}/Referrals?specialtyId={_session.SpecialtyId}&status=active");

        List<ReferralResult>? referrals;
        try { referrals = await _api.GetReferrals(_session.PatientId!, _session.SpecialtyId!); }
        catch (Exception ex)
        {
            ConversationUI.Error($"Referral lookup failed: {ex.Message}");
            ConversationUI.HandOff("system error during referral lookup");
            return false;
        }

        if (referrals == null || referrals.Count == 0)
        {
            ConversationUI.HandOff("no active referral on file — please obtain a referral from your primary care provider and call back");
            return false;
        }

        var referral = referrals[0];
        _session.ReferralId = referral.ReferralId;
        ConversationUI.ApiResult($"Active referral found (ID: {referral.ReferralId}, issued by {referral.IssuedBy}, expires {referral.ExpiresAt})");
        ConversationUI.Ivr($"I found an active referral from {referral.IssuedBy}. Let's find you an appointment.");
        return true;
    }

    // ── Step 7 — Slot Search ──────────────────────────────────────────────────

    private async Task<bool> Step7_SlotSearch()
    {
        ConversationUI.Separator();
        ConversationUI.Ivr("Let me search for available appointments.");

        var startDate = DateTime.Today.ToString("yyyy-MM-dd");
        var endDate = DateTime.Today.AddDays(30).ToString("yyyy-MM-dd");

        ConversationUI.ApiCall($"GET /Slot?specialtyId={_session.SpecialtyId}&locationId={_session.LocationId}&startDate={startDate}&endDate={endDate}&limit=3");

        List<SlotResult>? slots;
        try { slots = await _api.GetSlots(_session.SpecialtyId!, _session.LocationId!, startDate, endDate); }
        catch (Exception ex)
        {
            ConversationUI.Error($"Slot search failed: {ex.Message}");
            ConversationUI.HandOff("system error during slot search");
            return false;
        }

        if (slots == null || slots.Count == 0)
        {
            ConversationUI.HandOff("no available slots in the next 30 days — an agent will assist with scheduling");
            return false;
        }

        // Offer primary slot
        foreach (var slot in slots)
        {
            var offer = slots.IndexOf(slot) == 0
                ? "I have an appointment available:"
                : "How about this alternative:";

            ConversationUI.Ivr($"{offer} {slot.ProviderName} at {slot.LocationName} on {slot.StartTime}");
            bool accepted = ConversationUI.YesNo("Would you like this appointment?");
            if (accepted)
            {
                _session.SlotId = slot.SlotId;
                _session.ProviderName = slot.ProviderName;
                _session.LocationName = slot.LocationName;
                _session.AppointmentTime = slot.StartTime;
                ConversationUI.Ivr($"Excellent! I'll book that for you now.");
                return true;
            }
        }

        ConversationUI.HandOff("no offered slots were accepted — an agent will assist with finding a suitable time");
        return false;
    }

    // ── Step 8 — Book Appointment ─────────────────────────────────────────────

    private async Task<bool> Step8_BookAppointment()
    {
        ConversationUI.Separator();
        ConversationUI.ApiCall("POST /Appointment");

        AppointmentResponse? appointment;
        try
        {
            var req = new AppointmentRequest(_session.PatientId!, _session.SlotId!, _session.IntakeId!, _session.ReferralId);
            appointment = await _api.BookAppointment(req);
        }
        catch (Exception ex)
        {
            ConversationUI.Error($"Appointment booking failed: {ex.Message}");
            ConversationUI.HandOff("system error during booking — an agent will complete your appointment");
            return false;
        }

        _session.AppointmentId = appointment!.AppointmentId;
        ConversationUI.ApiResult($"Appointment booked (ID: {appointment.AppointmentId}, status: {appointment.Status})");
        return true;
    }

    // ── Step 9 — Create Encounter ─────────────────────────────────────────────

    private async Task Step9_CreateEncounter()
    {
        ConversationUI.ApiCall("POST /Encounter");
        try
        {
            var req = new EncounterRequest(
                _session.AppointmentId!, _session.PatientId!,
                _session.SpecialtyId!, _session.ReasonForVisit!, "scheduled");
            var encounter = await _api.CreateEncounter(req);
            ConversationUI.ApiResult($"Encounter created (ID: {encounter?.EncounterId})");
        }
        catch (Exception ex)
        {
            // Encounter failure does not block confirmation — per spec, independent error handling
            ConversationUI.Error($"Encounter creation failed (non-blocking): {ex.Message}");
        }
    }

    // ── Step 10 — Confirmation ────────────────────────────────────────────────

    private async Task Step10_SendConfirmation()
    {
        ConversationUI.Separator();
        ConversationUI.Ivr("How would you like to receive your confirmation?");
        int choice = ConversationUI.Menu("Select notification preference:", ["SMS and email", "SMS only", "Email only"]);
        var channels = choice switch
        {
            0 => new List<string> { "sms", "email" },
            1 => new List<string> { "sms" },
            _ => new List<string> { "email" }
        };

        ConversationUI.ApiCall("POST /Notification");
        try
        {
            var req = new NotificationRequest(
                _session.PatientId!,
                _session.AppointmentId!,
                channels,
                new NotificationDetails(
                    _session.ProviderName ?? "your provider",
                    _session.LocationName ?? "the clinic",
                    _session.AppointmentTime ?? string.Empty,
                    "Please arrive 15 minutes early and bring your insurance card."));

            var notification = await _api.SendNotification(req);
            ConversationUI.ApiResult($"Confirmation sent — SMS: {notification?.SmsStatus}, Email: {notification?.EmailStatus}");
        }
        catch (Exception ex)
        {
            ConversationUI.Error($"Confirmation delivery failed (non-blocking): {ex.Message}");
        }
    }

    // ── Farewell ──────────────────────────────────────────────────────────────

    private void Farewell()
    {
        ConversationUI.Separator();
        ConversationUI.Ivr($"Your appointment has been scheduled. A confirmation has been sent to you. " +
                           $"Your appointment is with {_session.ProviderName} at {_session.LocationName} " +
                           $"on {_session.AppointmentTime}. Thank you and have a great day!");
        ConversationUI.Separator();
    }
}
