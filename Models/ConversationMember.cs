namespace ProMessaging.Models
{
    public class ConversationMember
    {
        public int Id { get; set; }

        public int ConversationId { get; set; }
        public Conversation Conversation { get; set; } = default!;

        public string UserId { get; set; } = "";
        public ApplicationUser? User { get; set; }

        public bool IsAdmin { get; set; }
        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}