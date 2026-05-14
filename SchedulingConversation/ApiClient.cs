using System.Net.Http.Json;
using System.Text.Json;

namespace SchedulingConversation;

public class ApiClient
{
    private readonly HttpClient _http;
    private readonly string _appGuid;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ApiClient(HttpClient http, string appGuid)
    {
        _http = http;
        _appGuid = appGuid;
    }

    // Step 1 — Patient lookup
    public async Task<List<PatientResult>?> LookupPatient(string phone)
    {
        var url = $"/api/{_appGuid}/Patient?phone={Uri.EscapeDataString(phone)}";
        var response = await _http.GetAsync(url);

        if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return [];
        if (response.StatusCode == System.Net.HttpStatusCode.PartialContent) return null; // too many matches
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<PatientResult>>(JsonOpts);
    }

    // Step 2a — Record consent
    public async Task<ConsentResponse?> RecordConsent(string patientId, ConsentRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/api/{_appGuid}/Patient/{patientId}/Consents", request, JsonOpts);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ConsentResponse>(JsonOpts);
    }

    // Step 2b — Create patient
    public async Task<CreatePatientResponse?> CreatePatient(CreatePatientRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/api/{_appGuid}/Patient", request, JsonOpts);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CreatePatientResponse>(JsonOpts);
    }

    // Step 3 — Intake
    public async Task<IntakeResponse?> RecordIntake(string patientId, IntakeRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/api/{_appGuid}/Patient/{patientId}/Intake", request, JsonOpts);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<IntakeResponse>(JsonOpts);
    }

    // Step 4 — Coverage
    public async Task<CoverageResponse?> GetCoverage(string patientId, string specialtyId)
    {
        var response = await _http.GetAsync($"/api/{_appGuid}/Patient/{patientId}/Coverage?specialtyId={Uri.EscapeDataString(specialtyId)}");
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CoverageResponse>(JsonOpts);
    }

    // Step 5 — Specialty / referral requirement
    public async Task<SpecialtyResponse?> GetSpecialty(string specialtyId)
    {
        var response = await _http.GetAsync($"/api/{_appGuid}/Specialty/{Uri.EscapeDataString(specialtyId)}");
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SpecialtyResponse>(JsonOpts);
    }

    // Step 6 — Referral lookup
    public async Task<List<ReferralResult>?> GetReferrals(string patientId, string specialtyId, string status = "active")
    {
        var url = $"/api/{_appGuid}/Patient/{patientId}/Referrals?specialtyId={Uri.EscapeDataString(specialtyId)}&status={Uri.EscapeDataString(status)}";
        var response = await _http.GetAsync(url);
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return [];
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ReferralResult>>(JsonOpts);
    }

    // Step 7 — Slot search
    public async Task<List<SlotResult>?> GetSlots(string specialtyId, string locationId, string startDate, string endDate, int limit = 3)
    {
        var url = $"/api/{_appGuid}/Slot?specialtyId={Uri.EscapeDataString(specialtyId)}&locationId={Uri.EscapeDataString(locationId)}&startDate={Uri.EscapeDataString(startDate)}&endDate={Uri.EscapeDataString(endDate)}&limit={limit}";
        var response = await _http.GetAsync(url);
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return [];
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<SlotResult>>(JsonOpts);
    }

    // Step 8 — Book appointment
    public async Task<AppointmentResponse?> BookAppointment(AppointmentRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/api/{_appGuid}/Appointment", request, JsonOpts);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AppointmentResponse>(JsonOpts);
    }

    // Step 9 — Create encounter
    public async Task<EncounterResponse?> CreateEncounter(EncounterRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/api/{_appGuid}/Encounter", request, JsonOpts);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<EncounterResponse>(JsonOpts);
    }

    // Step 10 — Send notification
    public async Task<NotificationResponse?> SendNotification(NotificationRequest request)
    {
        var response = await _http.PostAsJsonAsync($"/api/{_appGuid}/Notification", request, JsonOpts);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<NotificationResponse>(JsonOpts);
    }
    
}
