using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ProMessaging.Models.ViewModels
{
    public class CreateGroupViewModel
    {
        [Required(ErrorMessage = "Grup adı zorunlu")]
        public string GroupName { get; set; } = "";

        // checkbox ile seçilecek userId'ler
        public List<string> SelectedUserIds { get; set; } = new();

        // ekranda listelenecek kullanıcılar
        public List<UserPickItem> Users { get; set; } = new();
    }
}