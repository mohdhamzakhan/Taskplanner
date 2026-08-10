using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Taskplanner.Core.DTOs;
using Taskplanner.Core.Entities;
using Taskplanner.Core.Interfaces;
using Taskplanner.Infrastructure.Data;

namespace Taskplanner.Infrastructure.Services;

public class ChromaService : IChromaService
{
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _config;
    private readonly ILogger<ChromaService> _logger;
    private readonly IHubContext<AiSuggestionHub> _hub;

    private string ChromaBaseUrl => (_config["ChromaDb:BaseUrl"] ?? "http://localhost:8000").TrimEnd('/');
    private string OllamaBaseUrl => (_config["Ollama:BaseUrl"] ?? "http://localhost:11434").TrimEnd('/');
    private string OllamaModel => _config["Ollama:Model"] ?? "llama3";
    private int MaxDocs => int.Parse(_config["ChromaDb:MaxDocumentsToAnalyze"] ?? "100");
    private int LookbackDays => int.Parse(_config["ChromaDb:LookbackDays"] ?? "30");
    private string Tenant => _config["ChromaDb:Tenant"] ?? "default_tenant";
    private string Database => _config["ChromaDb:Database"] ?? "default_database";

    private string V2Base => $"{ChromaBaseUrl}/api/v2/tenants/{Tenant}/databases/{Database}";

    public ChromaService(
        AppDbContext db,
        IHttpClientFactory http,
        IConfiguration config,
        ILogger<ChromaService> logger,
        IHubContext<AiSuggestionHub> hub)
    {
        _db = db;
        _http = http;
        _config = config;
        _logger = logger;
        _hub = hub;
    }

    public async Task RegisterCollectionAsync(string ldapUid, RegisterChromaCollectionDto dto)
    {
        var existing = await _db.UserChromaCollections
            .FirstOrDefaultAsync(x => x.LdapUid == ldapUid);

        if (existing == null)
        {
            _db.UserChromaCollections.Add(new UserChromaCollection
            {
                LdapUid = ldapUid,
                CollectionId = dto.CollectionId,
                CollectionName = dto.CollectionName,
                UserEmailHash = dto.UserEmailHash,
                RegisteredAt = DateTime.Now
            });
        }
        else
        {
            existing.CollectionId = dto.CollectionId;
            existing.CollectionName = dto.CollectionName;
            existing.UserEmailHash = dto.UserEmailHash;
        }

        await _db.SaveChangesAsync();
    }

    public async Task<UserChromaCollection?> GetCollectionAsync(string ldapUid)
    {
        return await _db.UserChromaCollections
            .FirstOrDefaultAsync(x => x.LdapUid == ldapUid);
    }

    public async Task<List<ChromaCollectionDto>> ListAllCollectionsAsync()
    {
        return await _db.UserChromaCollections
            .Select(x => new ChromaCollectionDto
            {
                Id = x.Id,
                CollectionId = x.CollectionId,
                CollectionName = x.CollectionName,
                LastSyncedAt = x.LastSyncedAt
            })
            .ToListAsync();
    }

    public async Task<List<AiTaskSuggestionDto>> GetAiTaskSuggestionsAsync(string ldapUid)
    {
        var collection = await GetCollectionAsync(ldapUid);

        if (collection == null)
            return new List<AiTaskSuggestionDto>();

        var cutoffDate = collection.LastSyncedAt.HasValue
    ? collection.LastSyncedAt.Value
    : DateTime.Today.AddDays(-Math.Min(7, LookbackDays));

        var docs = await FetchDocumentsAsync(collection.CollectionId, cutoffDate);

        if (!docs.Any())
            return new List<AiTaskSuggestionDto>();

      
        var existingIds = (await _db.Tasks
            .Where(x => x.ChromaDocumentId != null)
            .Select(x => x.ChromaDocumentId!)
            .ToListAsync())
            .ToHashSet();

        var result = new List<AiTaskSuggestionDto>();

        foreach (var doc in docs)
        {
            if (existingIds.Contains(doc.Id))
            {
                result.Add(new AiTaskSuggestionDto
                {
                    SourceDocumentId = doc.Id,
                    SourceText = Truncate(doc.Text, 200),
                    AlreadyExists = true,
                    Title = "Already processed"
                });

                continue;
            }

            var ai = await ExtractWithOllamaAsync(doc);

            if (ai != null)
                result.Add(ai);
        }

        collection.LastSyncedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return result;
    }

    public async Task ProcessLiveAsync(string ldapUid, int? days = null)
    {
        try
        {
            // Fetch only valid recent docs
            var effectiveDays = Math.Min(days ?? LookbackDays, 7);
            var docs = await GetAiDocumentsAsync(ldapUid, effectiveDays);

            if (docs == null)
                docs = new List<ChromaDoc>();

            int total = docs.Count;
            int done = 0;

            // Notify frontend scan started
            await _hub.Clients.User(ldapUid)
                .SendAsync("Started", total);

            // Nothing to scan
            if (total == 0)
            {
                await _hub.Clients.User(ldapUid)
                    .SendAsync("Completed");

                return;
            }

            // Prevent duplicate cards in same run
            var sentIds = new HashSet<string>();

            foreach (var doc in docs)
            {
                try
                {
                    _logger.LogInformation(
                        "Scanning document {Done}/{Total} : {DocId}",
                        done + 1,
                        total,
                        doc.Id);

                    // AI Extraction
                    var ai = await ExtractWithOllamaAsync(doc);

                    // Send only if valid suggestion
                    if (ai != null)
                    {
                        // fallback source id
                        ai.SourceDocumentId ??= doc.Id;

                        if (!sentIds.Contains(ai.SourceDocumentId))
                        {
                            sentIds.Add(ai.SourceDocumentId);

                            await _hub.Clients.User(ldapUid)
                                .SendAsync("Suggestion", ai);
                        }
                    }
                }
                catch (Exception exDoc)
                {
                    _logger.LogWarning(
                        exDoc,
                        "Failed processing document {DocId}",
                        doc.Id);

                    // continue next doc
                }

                done++;

                // Progress after processing document
                await _hub.Clients.User(ldapUid)
                    .SendAsync("Progress", done, total);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Live scan failed for user {Uid}",
                ldapUid);

            await _hub.Clients.User(ldapUid)
                .SendAsync(
                    "Error",
                    "Scanning failed. Please try again.");
        }
        finally
        {
            // ← Add this
            var collection = await _db.UserChromaCollections
                .FirstOrDefaultAsync(x => x.LdapUid == ldapUid);

            if (collection != null)
            {
                collection.LastSyncedAt = DateTime.Now;
                await _db.SaveChangesAsync();
            }
            // Always stop loader
            await _hub.Clients.User(ldapUid)
                .SendAsync("Completed");
        }
    }

    private async Task<List<ChromaDoc>>
        GetAiDocumentsAsync(string ldapUid, int? days = null)
    {
        var collection =
            await _db.UserChromaCollections
                .FirstOrDefaultAsync(x =>
                    x.LdapUid == ldapUid);

        if (collection == null)
            return new List<ChromaDoc>();

        // Use lastSyncedAt if available, otherwise fall back to days
        DateTime cutoff = collection.LastSyncedAt.HasValue
            ? collection.LastSyncedAt.Value
            : DateTime.Now.AddDays(-(days ?? LookbackDays));

        // Replace with your real Chroma fetch logic
        return await FetchDocumentsAsync(collection.CollectionId, cutoff);
    }

    private async Task<List<ChromaDoc>> FetchDocumentsAsync(string collectionId, DateTime cutoff)
    {
        var client = _http.CreateClient("chroma");

        var docs = await TryPostGetV2Async(client, collectionId, cutoff);
        if (docs.Any()) return docs;

        return await TryGetItemsV2Async(client, collectionId, cutoff);
    }

    private async Task<List<ChromaDoc>> TryPostGetV2Async(
     HttpClient client,
     string collectionId,
     DateTime cutoff)           // ← add parameter
    {
        try
        {
            var url = $"{V2Base}/collections/{collectionId}/get";

            var body = JsonSerializer.Serialize(new
            {
                offset = 0,
                include = new[] { "documents", "metadatas" }
            });

            var resp = await client.PostAsync(
                url,
                new StringContent(body, Encoding.UTF8, "application/json"));

            if (!resp.IsSuccessStatusCode)
                return new List<ChromaDoc>();

            var docs = await ParseResponse(resp);

            return docs
                .Where(x => x.ReceivedTime.HasValue && x.ReceivedTime.Value >= cutoff)
                .OrderByDescending(x => x.ReceivedTime)
                .ToList();                              // ← uses passed cutoff now
        }
        catch
        {
            return new List<ChromaDoc>();
        }
    }

    private async Task<List<ChromaDoc>> TryGetItemsV2Async(
    HttpClient client,
    string collectionId,
    DateTime cutoff)           // ← add parameter
    {
        try
        {
            var url = $"{V2Base}/collections/{collectionId}/items?limit=500&offset=0&include=documents&include=metadatas";

            var resp = await client.GetAsync(url);

            if (!resp.IsSuccessStatusCode)
                return new List<ChromaDoc>();

            var parsed = await ParseResponse(resp);

            // ← filter by cutoff here too
            return parsed
                .Where(x => x.ReceivedTime.HasValue && x.ReceivedTime.Value >= cutoff)
                .OrderByDescending(x => x.ReceivedTime)
                .ToList();
        }
        catch
        {
            return new List<ChromaDoc>();
        }
    }

    private async Task<List<ChromaDoc>> ParseResponse(HttpResponseMessage resp)
    {
        var json = await resp.Content.ReadAsStringAsync();

        var data = JsonSerializer.Deserialize<ChromaGetResult>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

        if (data?.Ids == null)
            return new List<ChromaDoc>();

        var list = new List<ChromaDoc>();

        for (int i = 0; i < data.Ids.Count; i++)
        {
            var txt = data.Documents?.ElementAtOrDefault(i) ?? "";

            if (string.IsNullOrWhiteSpace(txt))
                continue;

            var meta = data.Metadatas?.ElementAtOrDefault(i);

            list.Add(new ChromaDoc
            {
                Id = data.Ids[i],
                Text = txt,
                Subject = GetMeta(meta, "subject"),
                Sender = GetMeta(meta, "sender") ?? GetMeta(meta, "from"),
                ReceivedTime =
        DateTime.TryParse(
            GetMeta(meta, "received_time"),
            out var dt)
        ? dt
        : null
            });
        }

        return list;
    }

    private async Task<AiTaskSuggestionDto?> ExtractWithOllamaAsync(ChromaDoc doc)
    {
        try
        {
            var client = _http.CreateClient("ollama");

            var request = new
            {
                model = OllamaModel,
                prompt = BuildPrompt(doc),
                stream = false,
                format = "json",
                options = new
                {
                    temperature = 0.1
                }
            };

            var response = await client.PostAsync(
                $"{OllamaBaseUrl}/api/generate",
                new StringContent(
                    JsonSerializer.Serialize(request),
                    Encoding.UTF8,
                    "application/json"));

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Ollama request failed: {Status}",
                    response.StatusCode);

                return null;
            }

            var json = await response.Content.ReadAsStringAsync();

            _logger.LogInformation(
                "Ollama Raw Response: {Json}",
                json);

            var outer = JsonSerializer.Deserialize<OllamaResponse>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            string? raw = null;

            // Standard models
            if (!string.IsNullOrWhiteSpace(outer?.Response))
                raw = outer.Response;

            // Thinking models like qwen/deepseek
            if (string.IsNullOrWhiteSpace(raw) &&
                !string.IsNullOrWhiteSpace(outer?.Thinking))
                raw = outer.Thinking;

            // Final fallback → full json body
            if (string.IsNullOrWhiteSpace(raw))
                raw = json;

            raw = raw!
                .Trim()
                .Replace("```json", "")
                .Replace("```", "")
                .Trim();

            // Try extract JSON object if wrapped text exists
            var firstBrace = raw.IndexOf('{');
            var lastBrace = raw.LastIndexOf('}');

            if (firstBrace >= 0 &&
                lastBrace > firstBrace)
            {
                raw = raw.Substring(
                    firstBrace,
                    lastBrace - firstBrace + 1);
            }

            _logger.LogInformation(
                "Parsed JSON Block: {Raw}",
                raw);

            var extracted =
                JsonSerializer.Deserialize<OllamaExtraction>(
                    raw,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

            if (extracted == null)
                return null;

            if (!extracted.HasTask)
                return null;

            return new AiTaskSuggestionDto
            {
                Title =
                    string.IsNullOrWhiteSpace(extracted.Title)
                        ? "Untitled Task"
                        : extracted.Title,

                Description =
                    extracted.Description ?? "",

                SuggestedPriority =
                    NormalizePriority(
                        extracted.Priority),

                SuggestedDepartment =
                    NormalizeDepartment(
                        extracted.Department),

                SourceDocumentId = doc.Id,

                SourceText =
                    Truncate(doc.Text, 300),

                AlreadyExists = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Ollama extraction failed");

            return null;
        }
    }

    private class OllamaResponse
    {
        public string? Response { get; set; }

        public string? Thinking { get; set; }

        public bool Done { get; set; }
    }

    private class OllamaExtraction
    {
        [JsonPropertyName("has_task")]
        public bool HasTask { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("priority")]
        public string? Priority { get; set; }

        [JsonPropertyName("department")]
        public string? Department { get; set; }
    }

    private static string BuildPrompt(ChromaDoc doc)
    {
        var cleanBody = ExtractLatestMessage(doc.Text);

        return $$"""
You are an enterprise task extraction assistant for an internal business task management system used by Finance, HR, IT, Sales, Purchase, Admin, Operations, and Management teams in an Indian corporate environment.

Your job is to analyze emails, replies, forwarded chains, meeting notes, and business communications, then determine whether they contain an actionable task.

━━━━━━━━━━━━━━━━━━━━━━
EMAIL INPUT
━━━━━━━━━━━━━━━━━━━━━━

Subject: {{doc.Subject ?? "N/A"}}

From: {{doc.Sender ?? "N/A"}}

LATEST MESSAGE:
{{Truncate(cleanBody, 1200)}}

FULL EMAIL:
{{Truncate(doc.Text, 1400)}}

━━━━━━━━━━━━━━━━━━━━━━
CRITICAL REPLY CHAIN RULE
━━━━━━━━━━━━━━━━━━━━━━

For forwarded/reply emails:

1. ALWAYS prioritize the newest/topmost text written before quoted sections like:

From:
Sent:
To:
Cc:
Subject:
-----Original Message-----

2. If the topmost lines contain instructions, treat them as latest request.

3. Ignore old completed requests in lower quoted thread.

━━━━━━━━━━━━━━━━━━━━━━
IMMEDIATE TASK TRIGGERS
━━━━━━━━━━━━━━━━━━━━━━

If latest message contains any of these phrases, set has_task=true:

- Please prepare
- Kindly prepare
- Please submit
- Kindly submit
- Please share
- Kindly share
- Please verify
- Kindly verify
- Please confirm
- Kindly confirm
- Please arrange
- Kindly arrange
- Need approval
- Please update
- Please review
- Please complete
- Please send
- Follow up
- Resolve issue

Examples:

Please prepare 26BPR before 14th May
Kindly share budget by EOD
Please verify asset list
Need approval today

━━━━━━━━━━━━━━━━━━━━━━
BUSINESS ABBREVIATION RULE
━━━━━━━━━━━━━━━━━━━━━━

These may indicate tasks:

BPR
Budget
Capex
Opex
PO
GRN
MIS
Forecast
Closing
GST
Invoice
Ledger
Audit
Payroll
Asset Register

━━━━━━━━━━━━━━━━━━━━━━
TASK DETECTION RULES
━━━━━━━━━━━━━━━━━━━━━━

Set "has_task": true ONLY if someone needs to take action such as:

Review
Verify
Approve
Confirm
Submit
Send
Share
Prepare
Schedule
Arrange
Update
Correct
Resolve
Fix
Investigate
Follow up
Provide
Complete
Install
Escalate
Check
Reconcile
Pay
Release
Close
Renew

━━━━━━━━━━━━━━━━━━━━━━
SET has_task=false FOR:
━━━━━━━━━━━━━━━━━━━━━━

- Greetings only
- Thank you / noted / acknowledged
- Newsletters
- FYI only emails
- Auto-generated notifications
- OTP / receipts
- Informational circulars
- Passive CC emails
- No next action required

━━━━━━━━━━━━━━━━━━━━━━
PRIORITY RULES
━━━━━━━━━━━━━━━━━━━━━━

Critical:
- Today urgent
- Escalation
- System down
- Production stopped
- Legal/compliance issue

High:
- Deadline mentioned
- Due within 1-3 days
- Budget / finance closing
- Management requested

Medium:
- Normal review / follow-up

Low:
- Routine non-urgent action

━━━━━━━━━━━━━━━━━━━━━━
DEPARTMENT VALUES
━━━━━━━━━━━━━━━━━━━━━━

Use ONLY one:

HR
IT
Sales
Finance
Purchase
Admin
Operations
Management
null

━━━━━━━━━━━━━━━━━━━━━━
TITLE RULES
━━━━━━━━━━━━━━━━━━━━━━

- Must start with action verb
- Under 100 chars
- Clear professional wording

Good:
Prepare 26BPR Before 14 May
Review Asset List and Confirm Changes
Approve Vendor Payment Request

━━━━━━━━━━━━━━━━━━━━━━
DESCRIPTION RULES
━━━━━━━━━━━━━━━━━━━━━━

Summarize exact task in one sentence with deadline if available.

━━━━━━━━━━━━━━━━━━━━━━
OUTPUT RULES
━━━━━━━━━━━━━━━━━━━━━━

Return ONLY valid JSON.
No markdown.
No explanation.

━━━━━━━━━━━━━━━━━━━━━━
JSON FORMAT
━━━━━━━━━━━━━━━━━━━━━━

{
  "has_task": true,
  "title": "Prepare 26BPR Before 14 May",
  "description": "Prepare the 26BPR using attached expense and capex format before 14 May.",
  "priority": "High",
  "department": "Finance"
}
""";
    }

    private static string ExtractLatestMessage(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        var markers = new[]
        {
        "\nFrom:",
        "\r\nFrom:",
        "\nSent:",
        "\r\nSent:",
        "\nSubject:",
        "\r\nSubject:",
        "-----Original Message-----",
        "From: "
    };

        var cut = text.Length;

        foreach (var marker in markers)
        {
            var idx = text.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

            if (idx > 0 && idx < cut)
                cut = idx;
        }

        var latest = text[..cut].Trim();

        latest = Regex.Replace(latest, @"\n{3,}", "\n\n");

        return latest;
    }

    private static DateTime? ExtractDate(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var patterns = new[]
        {
        @"Sent:\s*(\d{1,2}\s+[A-Za-z]+\s+\d{4}\s+\d{1,2}:\d{2})",
        @"Sent:\s*(\d{1,2}\s+[A-Za-z]+\s+\d{4})",
        @"(\d{1,2}\s+[A-Za-z]+\s+\d{4})",
        @"(\d{1,2}-[A-Za-z]{3}-\d{2,4})",
        @"(\d{1,2}/\d{1,2}/\d{2,4})",
        @"(\d{1,2}\.\d{1,2}\.\d{2,4})"
    };

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);

            if (!match.Success)
                continue;

            var value = match.Groups[1].Value.Trim();

            if (DateTime.TryParse(value, out var dt))
                return dt;
        }

        return null;
    }

    private static string NormalizePriority(string? p) =>
        p?.ToLower() switch
        {
            "low" => "Low",
            "high" => "High",
            "critical" => "Critical",
            _ => "Medium"
        };

    private static string? NormalizeDepartment(string? d) =>
        d?.ToLower() switch
        {
            "hr" => "HR",
            "it" => "IT",
            "sales" => "Sales",
            "management" => "Management",
            _ => null
        };

    private static string? GetMeta(
        Dictionary<string, object>? meta,
        string key)
    {
        if (meta == null) return null;

        return meta.TryGetValue(key, out var v)
            ? v?.ToString()
            : null;
    }

    private static string Truncate(string text, int max)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        return text.Length <= max
            ? text
            : text[..max] + "...";
    }

    private record ChromaDoc
    {
        public string Id { get; init; } = "";
        public string Text { get; init; } = "";
        public string? Subject { get; init; }
        public string? Sender { get; init; }

        public DateTime? ReceivedTime { get; set; }
    }

    private class ChromaGetResult
    {
        public List<string>? Ids { get; set; }
        public List<string>? Documents { get; set; }
        public List<Dictionary<string, object>?>? Metadatas { get; set; }
    }
}