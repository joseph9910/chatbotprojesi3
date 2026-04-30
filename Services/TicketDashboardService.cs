using chatbot_proje.Models;

namespace chatbot_proje.Services
{
    public static class TicketDashboardService
    {
        public static TicketDashboardViewModel Create(IEnumerable<TicketRecord> tickets)
        {
            var ordered = tickets
                .OrderByDescending(ticket => ticket.CreatedAtUtc)
                .ToList();

            return new TicketDashboardViewModel
            {
                TotalTickets = ordered.Count,
                OpenTickets = ordered.Count(ticket => IsStatus(ticket, "open")),
                ResolvedTickets = ordered.Count(ticket => IsStatus(ticket, "resolved")),
                HighPriorityTickets = ordered.Count(ticket => IsSeverity(ticket, "high")),
                CategoryBreakdown = ordered
                    .GroupBy(ticket => Normalize(ticket.Category, "general"))
                    .ToDictionary(group => group.Key, group => group.Count()),
                PriorityBreakdown = ordered
                    .GroupBy(ticket => Normalize(ticket.Severity, "medium"))
                    .ToDictionary(group => group.Key, group => group.Count()),
                RecentTickets = ordered.Take(20).ToList()
            };
        }

        private static bool IsStatus(TicketRecord ticket, string status)
        {
            return string.Equals(ticket.Status, status, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSeverity(TicketRecord ticket, string severity)
        {
            return string.Equals(ticket.Severity, severity, StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string? value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim().ToLowerInvariant();
        }
    }
}
