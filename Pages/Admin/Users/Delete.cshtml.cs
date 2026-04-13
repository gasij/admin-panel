using ktadmi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ktadmi.Pages.Admin.Users;

[Authorize(Policy = "AdminOnly")]
public class DeleteModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;

    public DeleteModel(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [BindProperty(SupportsGet = true)]
    public string Id { get; set; } = "";

    public string? Email { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (string.IsNullOrEmpty(Id))
            return NotFound();
        var user = await _userManager.FindByIdAsync(Id);
        if (user == null)
            return NotFound();
        var currentId = _userManager.GetUserId(User);
        if (user.Id == currentId)
        {
            TempData["Error"] = "Нельзя удалить свою учётную запись.";
            return RedirectToPage("Index");
        }
        Email = user.Email;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrEmpty(Id))
            return NotFound();
        var user = await _userManager.FindByIdAsync(Id);
        if (user == null)
            return RedirectToPage("Index");

        var currentId = _userManager.GetUserId(User);
        if (user.Id == currentId)
        {
            TempData["Error"] = "Нельзя удалить свою учётную запись.";
            return RedirectToPage("Index");
        }

        await _userManager.DeleteAsync(user);
        return RedirectToPage("Index");
    }
}
