namespace chatbot_proje.Models
{
    public class ChatMessage
    {
        public string Text { get; set; } = "";
        public bool IsBot { get; set; }
        public List<ChatOption>? Options { get; set; }
        public bool IsInput { get; set; }
        public string? InputPlaceholder { get; set; }
        public string? InputType { get; set; }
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
    }

    public class ChatSession
    {
        public string CurrentNodeId { get; set; } = "root";
        public string? SelectedCategory { get; set; }
        public Dictionary<string, string> UserInputs { get; set; } = new();
        public int AttemptCount { get; set; } = 0;
        public List<string> TriedSolutions { get; set; } = new();
        public string? LastSolutionCategory { get; set; }
    }
}
