using SchedulingConversation;

// ── Configuration ─────────────────────────────────────────────────────────────
// Override via environment variables:
//   SCHEDULING_API_BASE_URL   e.g. https://your-api-host.com
//   SCHEDULING_APP_GUID       your tenant applicationGuid
//   SCHEDULING_SPECIALTY_ID   the specialty being scheduled for
//   SCHEDULING_LOCATION_ID    the preferred location

var baseUrl     = Environment.GetEnvironmentVariable("SCHEDULING_API_BASE_URL") ?? "http://localhost:5019";
var appGuid     = Environment.GetEnvironmentVariable("SCHEDULING_APP_GUID")     ?? "71da0eda-b3a4-4cd3-8796-a0cf980f8af6";
var specialtyId = Environment.GetEnvironmentVariable("SCHEDULING_SPECIALTY_ID") ?? "sp-ortho";
var locationId  = Environment.GetEnvironmentVariable("SCHEDULING_LOCATION_ID")  ?? "loc-main";

Console.OutputEncoding = System.Text.Encoding.UTF8;

Console.ForegroundColor = ConsoleColor.DarkCyan;
Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
Console.WriteLine("║       New-Patient Scheduling — Conversation Simulat      ║");
Console.WriteLine("╚══════════════════════════════════════════════════════════╝");
Console.ResetColor();
Console.ForegroundColor = ConsoleColor.DarkGray;
Console.WriteLine($"  API:        {baseUrl}");
Console.WriteLine($"  App GUID:   {appGuid}");
Console.WriteLine($"  Specialty:  {specialtyId}");
Console.WriteLine($"  Location:   {locationId}");
Console.ResetColor();

// ── HTTP client ───────────────────────────────────────────────────────────────

using var httpClient = new HttpClient
{
    BaseAddress = new Uri(baseUrl),
    Timeout = TimeSpan.FromSeconds(320)
};

var apiClient = new ApiClient(httpClient, appGuid);

// ── Session ───────────────────────────────────────────────────────────────────

var session = new CallSession
{
    SpecialtyId = specialtyId,
    LocationId  = locationId
};

// ── Run conversation ──────────────────────────────────────────────────────────

var conversation = new SchedulingConversation.SchedulingConversation(apiClient, session);

try
{
    bool completed = await conversation.RunAsync();
    Console.WriteLine();
    Console.ForegroundColor = completed ? ConsoleColor.Green : ConsoleColor.Yellow;
    Console.WriteLine(completed ? "Call completed successfully." : "Call ended with agent transfer.");
    Console.ResetColor();
    return completed ? 0 : 1;
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"\nUnhandled error: {ex.Message}");
    Console.ResetColor();
    return 2;
}
