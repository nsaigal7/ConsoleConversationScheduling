namespace SchedulingConversation;

// ── Requests ─────────────────────────────────────────────────────────────────

public record ConsentRequest(string ConsentType, string ConsentedAt, string Channel);

public record CreatePatientRequest(
    string FirstName, string LastName,
    string DateOfBirth, string Phone);

public record IntakeRequest(
    string ReasonForVisit, string UrgencyLevel, string PriorCareHistory);

public record AppointmentRequest(
    string PatientId, string SlotId, string IntakeId, string? ReferralId);

public record EncounterRequest(
    string AppointmentId, string PatientId,
    string SpecialtyId, string ReasonForVisit, string Status);

public record NotificationRequest(
    string PatientId, string AppointmentId,
    List<string> Channels, NotificationDetails Details);

public record NotificationDetails(
    string ProviderName, string LocationName,
    string AppointmentTime, string PreVisitInstructions);

// ── Responses ────────────────────────────────────────────────────────────────

public record PatientResult(string Id, string Name, string Dob, string Phone);

public record ConsentResponse(string? ConsentId, string? Status);

public record CreatePatientResponse(string PatientId, string CreatedAt);

public record IntakeResponse(string IntakeId, string PatientId, string RecordedAt);

public record CoverageResponse(
    bool Eligible, string? PayerName, string? PlanName,
    decimal? Copay, bool RequiresPreAuth, string? SpecialtyId);

public record SpecialtyResponse(
    string SpecialtyId, string? Name,
    bool RequiresReferral, string? Description);

public record ReferralResult(
    string ReferralId, string? SpecialtyId, string? IssuedBy,
    string? IssuedAt, string? ExpiresAt, string? Status);

public record SlotResult(
    string SlotId, string? ProviderId, string? ProviderName,
    string? LocationId, string? LocationName,
    string? StartTime, string? EndTime);

public record AppointmentResponse(
    string AppointmentId, string? Status,
    string? SlotId, string? PatientId);

public record EncounterResponse(
    string EncounterId, string? AppointmentId,
    string? PatientId, string? Status);

public record NotificationResponse(
    string? NotificationId, string? SmsStatus, string? EmailStatus);

// ── Session context ───────────────────────────────────────────────────────────

public class CallSession
{
    public string? PatientId { get; set; }
    public string? PatientName { get; set; }
    public string? SpecialtyId { get; set; }
    public string? LocationId { get; set; }
    public string? IntakeId { get; set; }
    public string? ReferralId { get; set; }
    public string? SlotId { get; set; }
    public string? ProviderName { get; set; }
    public string? LocationName { get; set; }
    public string? AppointmentTime { get; set; }
    public string? AppointmentId { get; set; }
    public string? ReasonForVisit { get; set; }
}
