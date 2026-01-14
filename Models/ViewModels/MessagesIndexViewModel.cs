using System.Collections.Generic;
using ProMessaging.Models;

namespace ProMessaging.Models.ViewModels
{
    public class MessagesIndexViewModel
    {
        public List<ApplicationUser> Users { get; set; } = new();
        public List<Conversation> Conversations { get; set; } = new();

        // ConversationId -> Başlık 
        public Dictionary<int, string> ConversationTitles { get; set; } = new();
    }
}