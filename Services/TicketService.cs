using System.Text.Json;
using chatbot_proje.Models;

namespace chatbot_proje.Services
{
    public interface ITicketService
    {
        TicketRecord Create(TicketCreateRequest request);
        IReadOnlyList<TicketRecord> List();
        TicketRecord? UpdateStatus(string id, string status);
    }

    public class FileTicketService : ITicketService
    {
        private readonly string _filePath;
        private readonly object _lock = new();
        private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

        public FileTicketService(IWebHostEnvironment environment)
            : this(Path.Combine(environment.ContentRootPath, "App_Data"))
        {
        }

        public FileTicketService(string storageRoot)
        {
            Directory.CreateDirectory(storageRoot);
            _filePath = Path.Combine(storageRoot, "tickets.json");
        }

        public TicketRecord Create(TicketCreateRequest request)
        {
            lock (_lock)
            {
                var tickets = ReadTickets();
                var ticket = new TicketRecord
                {
                    Id = CreateTicketId(tickets.Count + 1),
                    Language = NormalizeLanguage(request.Language),
                    Category = string.IsNullOrWhiteSpace(request.Category) ? "general" : request.Category,
                    Severity = string.IsNullOrWhiteSpace(request.Severity) ? "medium" : request.Severity,
                    Status = "open",
                    UserDescription = string.IsNullOrWhiteSpace(request.UserDescription)
                        ? "No description provided."
                        : request.UserDescription.Trim(),
                    TriedSteps = request.TriedSteps.Where(step => !string.IsNullOrWhiteSpace(step)).ToList(),
                    CreatedAtUtc = DateTime.UtcNow
                };

                tickets.Add(ticket);
                WriteTickets(tickets);
                return ticket;
            }
        }

        public IReadOnlyList<TicketRecord> List()
        {
            lock (_lock)
            {
                return ReadTickets()
                    .OrderByDescending(ticket => ticket.CreatedAtUtc)
                    .ToList();
            }
        }

        public TicketRecord? UpdateStatus(string id, string status)
        {
            if (!IsAllowedStatus(status))
            {
                return null;
            }

            lock (_lock)
            {
                var tickets = ReadTickets();
                var ticket = tickets.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
                if (ticket is null)
                {
                    return null;
                }

                ticket.Status = status;
                WriteTickets(tickets);
                return ticket;
            }
        }

        private List<TicketRecord> ReadTickets()
        {
            if (!File.Exists(_filePath))
            {
                return new List<TicketRecord>();
            }

            try
            {
                var json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new List<TicketRecord>();
                }

                return JsonSerializer.Deserialize<List<TicketRecord>>(json) ?? new List<TicketRecord>();
            }
            catch (JsonException)
            {
                return new List<TicketRecord>();
            }
        }

        private void WriteTickets(List<TicketRecord> tickets)
        {
            File.WriteAllText(_filePath, JsonSerializer.Serialize(tickets, _jsonOptions));
        }

        private static string CreateTicketId(int sequence)
        {
            return $"IT-{DateTime.UtcNow:yyyyMMdd}-{sequence:0000}";
        }

        private static string NormalizeLanguage(string? language)
        {
            return language?.StartsWith("en", StringComparison.OrdinalIgnoreCase) == true ? "en" : "tr";
        }

        private static bool IsAllowedStatus(string status)
        {
            return status is "open" or "in_progress" or "resolved";
        }
    }
}
