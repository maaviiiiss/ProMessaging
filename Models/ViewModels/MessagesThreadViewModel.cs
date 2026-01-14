using System.Collections.Generic;
using ProMessaging.Models;

namespace ProMessaging.Models.ViewModels
{
    public class MessagesThreadViewModel
    {
        public int ConversationId { get; set; }
        public string Title { get; set; } = "";
        public bool IsGroup { get; set; }

        
        public string GroupName { get; set; } = "";

        public List<Message> Messages { get; set; } = new();

        public string Text { get; set; } = "";
    }
}