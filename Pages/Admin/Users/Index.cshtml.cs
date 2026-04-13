using ktadmi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ktadmi.Pages.Admin.Users;

[Authorize(Policy = "AdminOnly")]
public class IndexModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;

    public IndexModel(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public IList<UserRow> Users { get; set; } = [];

    public class UserRow
    {
        public string Id { get; set; } = "";
        public string Email { get; set; } = "";
        public string Roles { get; set; } = "";
    }

    public async Task OnGetAsync()
    {
        var list = new List<UserRow>();
        foreach (var u in _userManager.Users.OrderBy(x => x.Email))
        {
            var roles = await _userManager.GetRolesAsync(u);
            list.Add(new UserRow
            {
                Id = u.Id,
                Email = u.Email ?? u.UserName ?? "",
                Roles = string.Join(", ", roles)
            });
        }
        Users = list;
    }
}
