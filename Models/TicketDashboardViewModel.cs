namespace chatbot_proje.Models
{
    public class TicketDashboardViewModel
    {
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public int ResolvedTickets { get; set; }
        public int HighPriorityTickets { get; set; }
        public IReadOnlyDictionary<string, int> CategoryBreakdown { get; set; } = new Dictionary<string, int>();
        public IReadOnlyDictionary<string, int> PriorityBreakdown { get; set; } = new Dictionary<string, int>();
        public IReadOnlyList<TicketRecord> RecentTickets { get; set; } = new List<TicketRecord>();
    }
}
