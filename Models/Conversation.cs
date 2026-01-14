namespace ProMessaging.Models
{
    public class Conversation
    {
        public int Id { get; set; }
        public bool IsGroup { get; set; }
        public string? GroupName { get; set; }   
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<ConversationMember> Members { get; set; } = new();
        public List<Message> Messages { get; set; } = new();
    }
}