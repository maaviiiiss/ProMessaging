using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ProMessaging.Models.ViewModels
{
    public class BulkMessageViewModel
    {
        public List<UserPickItem> Users { get; set; } = new();

        public List<string> SelectedUserIds { get; set; } = new();

        [Required(ErrorMessage = "Mesaj boş olamaz")]
        public string Text { get; set; } = "";
    }
}