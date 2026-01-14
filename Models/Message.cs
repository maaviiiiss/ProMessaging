using System;
using System.ComponentModel.DataAnnotations;

namespace ProMessaging.Models
{
    public class Message
    {
        public int Id { get; set; }

        public int ConversationId { get; set; }
        public Conversation? Conversation { get; set; }

        [Required]
        public string SenderUserId { get; set; } = "";   

        public ApplicationUser? SenderUser { get; set; } 

        [Required]
        public string Text { get; set; } = "";

        public DateTime SentAt { get; set; } = DateTime.UtcNow;
    }
}