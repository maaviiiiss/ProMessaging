using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProMessaging.Data;
using ProMessaging.Models;
using ProMessaging.Models.ViewModels;

namespace ProMessaging.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessagesController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // Liste ekranı: Kişiler + Gruplar/Sohbetler
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var meId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(meId))
                return Challenge();

            // Kişiler (kendim hariç)
            var users = await _db.Users
                .Where(u => u.Id != meId)
                .OrderBy(u => u.Email)
                .ToListAsync();

            // Üye olduğum konuşmalar
            var conversations = await _db.ConversationMembers
                .Where(cm => cm.UserId == meId)
                .Select(cm => cm.Conversation)
                .OrderByDescending(c => c.Id)
                .ToListAsync();

            // Başlıkları düzgün göstermek için
            var convoTitles = new Dictionary<int, string>();

            foreach (var c in conversations)
            {
                if (c.IsGroup)
                {
                    convoTitles[c.Id] = string.IsNullOrWhiteSpace(c.GroupName) ? "Grup" : c.GroupName!;
                }
                else
                {
                    // birebir ise: karşı tarafın emaili
                    var otherUserId = await _db.ConversationMembers
                        .Where(cm => cm.ConversationId == c.Id && cm.UserId != meId)
                        .Select(cm => cm.UserId)
                        .FirstOrDefaultAsync();

                    var other = await _db.Users.FirstOrDefaultAsync(u => u.Id == otherUserId);
                    convoTitles[c.Id] = other?.Email ?? "Birebir Sohbet";
                }
            }

            var vm = new MessagesIndexViewModel
            {
                Users = users,
                Conversations = conversations,
                ConversationTitles = convoTitles
            };

            return View(vm);
        }

        // Kişiye tıklayınca -> birebir sohbeti aç / yoksa oluştur
        [HttpGet]
        public async Task<IActionResult> Start(string userId)
        {
            var meId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(meId))
                return Challenge();

            if (string.IsNullOrWhiteSpace(userId) || userId == meId)
                return RedirectToAction(nameof(Index));

            
            var existingId = await _db.Conversations
                .Where(c => !c.IsGroup)
                .Where(c =>
                    _db.ConversationMembers.Count(m => m.ConversationId == c.Id && (m.UserId == meId || m.UserId == userId)) == 2
                )
                .Select(c => c.Id)
                .FirstOrDefaultAsync();

            if (existingId != 0)
                return RedirectToAction(nameof(Thread), new { id = existingId });

            
            var convo = new Conversation { IsGroup = false };
            _db.Conversations.Add(convo);
            await _db.SaveChangesAsync();

            _db.ConversationMembers.Add(new ConversationMember { ConversationId = convo.Id, UserId = meId });
            _db.ConversationMembers.Add(new ConversationMember { ConversationId = convo.Id, UserId = userId });
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Thread), new { id = convo.Id });
        }

        //  Sohbet ekranı
        [HttpGet]
        public async Task<IActionResult> Thread(int id)
        {
            var meId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(meId))
                return Challenge();

            // Üye miyim?
            var isMember = await _db.ConversationMembers.AnyAsync(cm => cm.ConversationId == id && cm.UserId == meId);
            if (!isMember)
                return Forbid();

            var convo = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == id);
            if (convo == null)
                return NotFound();

            var messages = await _db.Messages
                .Where(m => m.ConversationId == id)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            string title;
            if (convo.IsGroup)
            {
                title = string.IsNullOrWhiteSpace(convo.GroupName) ? "Grup" : convo.GroupName!;
            }
            else
            {
                var otherId = await _db.ConversationMembers
                    .Where(cm => cm.ConversationId == id && cm.UserId != meId)
                    .Select(cm => cm.UserId)
                    .FirstOrDefaultAsync();

                var other = await _db.Users.FirstOrDefaultAsync(u => u.Id == otherId);
                title = other?.Email ?? "Birebir Sohbet";
            }

            var vm = new MessagesThreadViewModel
            {
                ConversationId = id,
                Title = title,
                IsGroup = convo.IsGroup,
                GroupName = convo.GroupName ?? "",
                Messages = messages,
                Text = ""
            };

            return View(vm);
        }

        //  Mesaj gönder 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int conversationId, string text)
        {
            var meId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(meId))
                return Challenge();

            if (conversationId <= 0)
                return RedirectToAction(nameof(Index));

            if (string.IsNullOrWhiteSpace(text))
                return RedirectToAction(nameof(Thread), new { id = conversationId });

            // üye miyim?
            var isMember = await _db.ConversationMembers.AnyAsync(cm => cm.ConversationId == conversationId && cm.UserId == meId);
            if (!isMember)
                return Forbid();

            var msg = new Message
            {
                ConversationId = conversationId,
                SenderUserId = meId,
                Text = text.Trim(),
                SentAt = DateTime.UtcNow
            };

            _db.Messages.Add(msg);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Thread), new { id = conversationId });
        }

        //  Grup oluştur (GET)
        [HttpGet]
        public async Task<IActionResult> CreateGroup()
        {
            var meId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(meId))
                return Challenge();

            var users = await _db.Users
                .Where(u => u.Id != meId)
                .OrderBy(u => u.Email)
                .Select(u => new UserPickItem
                {
                    Id = u.Id,
                    Email = u.Email ?? "",
                    UserName = u.UserName ?? ""
                })
                .ToListAsync();

            var vm = new CreateGroupViewModel
            {
                Users = users
            };

            return View(vm);
        }

        //  Grup oluştur (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateGroup(CreateGroupViewModel vm)
        {
            var meId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(meId))
                return Challenge();

            if (string.IsNullOrWhiteSpace(vm.GroupName))
                ModelState.AddModelError(nameof(vm.GroupName), "Grup adı zorunlu.");

            if (vm.SelectedUserIds == null || vm.SelectedUserIds.Count == 0)
                ModelState.AddModelError(nameof(vm.SelectedUserIds), "En az 1 kullanıcı seçmelisin.");

            if (!ModelState.IsValid)
            {
                vm.Users = await _db.Users
                    .Where(u => u.Id != meId)
                    .OrderBy(u => u.Email)
                    .Select(u => new UserPickItem
                    {
                        Id = u.Id,
                        Email = u.Email ?? "",
                        UserName = u.UserName ?? ""
                    })
                    .ToListAsync();

                return View(vm);
            }

            var convo = new Conversation
            {
                IsGroup = true,
                GroupName = vm.GroupName.Trim()
            };

            _db.Conversations.Add(convo);
            await _db.SaveChangesAsync();

            // seçilenler + kurucu
            var memberIds = vm.SelectedUserIds
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();

            if (!memberIds.Contains(meId))
                memberIds.Add(meId);

            foreach (var uid in memberIds)
            {
                _db.ConversationMembers.Add(new ConversationMember
                {
                    ConversationId = convo.Id,
                    UserId = uid
                });
            }

            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Thread), new { id = convo.Id });
        }

        // Toplu mesaj (GET)
        [HttpGet]
        public async Task<IActionResult> Bulk()
        {
            var meId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(meId))
                return Challenge();

            var users = await _db.Users
                .Where(u => u.Id != meId)
                .OrderBy(u => u.Email)
                .Select(u => new UserPickItem
                {
                    Id = u.Id,
                    Email = u.Email ?? "",
                    UserName = u.UserName ?? ""
                })
                .ToListAsync();

            var vm = new BulkMessageViewModel
            {
                Users = users
            };

            return View(vm);
        }

        // Toplu mesaj (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Bulk(BulkMessageViewModel vm)
        {
            var meId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(meId))
                return Challenge();

            if (vm.SelectedUserIds == null || vm.SelectedUserIds.Count == 0)
                ModelState.AddModelError(nameof(vm.SelectedUserIds), "En az 1 kişi seçmelisin.");

            if (string.IsNullOrWhiteSpace(vm.Text))
                ModelState.AddModelError(nameof(vm.Text), "Mesaj boş olamaz.");

            if (!ModelState.IsValid)
            {
                vm.Users = await _db.Users
                    .Where(u => u.Id != meId)
                    .OrderBy(u => u.Email)
                    .Select(u => new UserPickItem
                    {
                        Id = u.Id,
                        Email = u.Email ?? "",
                        UserName = u.UserName ?? ""
                    })
                    .ToListAsync();

                return View(vm);
            }

            
            foreach (var uid in vm.SelectedUserIds.Distinct())
            {
                if (string.IsNullOrWhiteSpace(uid) || uid == meId) continue;

                var convoId = await _db.Conversations
                    .Where(c => !c.IsGroup)
                    .Where(c =>
                        _db.ConversationMembers.Count(m => m.ConversationId == c.Id && (m.UserId == meId || m.UserId == uid)) == 2
                    )
                    .Select(c => c.Id)
                    .FirstOrDefaultAsync();

                if (convoId == 0)
                {
                    var convo = new Conversation { IsGroup = false };
                    _db.Conversations.Add(convo);
                    await _db.SaveChangesAsync();

                    _db.ConversationMembers.Add(new ConversationMember { ConversationId = convo.Id, UserId = meId });
                    _db.ConversationMembers.Add(new ConversationMember { ConversationId = convo.Id, UserId = uid });
                    await _db.SaveChangesAsync();

                    convoId = convo.Id;
                }

                _db.Messages.Add(new Message
                {
                    ConversationId = convoId,
                    SenderUserId = meId,
                    Text = vm.Text.Trim(),
                    SentAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
            TempData["Ok"] = "Toplu mesaj gönderildi.";

            return RedirectToAction(nameof(Index));
        }
    }
}