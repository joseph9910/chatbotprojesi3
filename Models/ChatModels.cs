namespace chatbot_proje.Models
{
    public enum ChatMessageType
    {
        Text,
        Question,
        Solution,
        Ticket,
        Status
    }

    public class ChatMessage
    {
        public string Text { get; set; } = "";
        public bool IsBot { get; set; }
        public List<ChatOption>? Options { get; set; }
        public bool IsInput { get; set; }
        public string? InputPlaceholder { get; set; }
        public string? InputType { get; set; }
        public string MessageType { get; set; } = ChatMessageType.Text.ToString().ToLowerInvariant();
        public string? Category { get; set; }
        public string? Severity { get; set; }
        public TicketRecord? Ticket { get; set; }
        public List<string>? SuggestedActions { get; set; }
    }

    public class ChatOption
    {
        public string Text { get; set; } = "";
        public string Value { get; set; } = "";
        public string? Icon { get; set; }
    }

    public class ChatRequest
    {
        public string? Message { get; set; }
        public string? OptionValue { get; set; }
        public string? Language { get; set; }
    }

    public class ChatSession
    {
        public string CurrentNodeId { get; set; } = "root";
        public string? SelectedCategory { get; set; }
        public string? LastIssueSummary { get; set; }
        public Dictionary<string, string> UserInputs { get; set; } = new();
        public int AttemptCount { get; set; } = 0;
        public List<string> TriedSolutions { get; set; } = new();
        public string? LastSolutionCategory { get; set; }
        public string Language { get; set; } = "tr";
        public TicketRecord? LastTicket { get; set; }
    }

    public class TicketCreateRequest
    {
        public string Language { get; set; } = "tr";
        public string Category { get; set; } = "general";
        public string Severity { get; set; } = "medium";
        public string UserDescription { get; set; } = "";
        public List<string> TriedSteps { get; set; } = new();
    }

    public class TicketRecord
    {
        public string Id { get; set; } = "";
        public string Language { get; set; } = "tr";
        public string Category { get; set; } = "general";
        public string Severity { get; set; } = "medium";
        public string Status { get; set; } = "open";
        public string UserDescription { get; set; } = "";
        public List<string> TriedSteps { get; set; } = new();
        public DateTime CreatedAtUtc { get; set; }
    }

    public class LanguageRequest
    {
        public string Language { get; set; } = "tr";
    }
}
