using System.ComponentModel.DataAnnotations;
using ktadmi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ktadmi.Pages.Admin.Users;

[Authorize(Policy = "AdminOnly")]
public class EditModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public EditModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [BindProperty(SupportsGet = true)]
    public string Id { get; set; } = "";

    [BindProperty]
    public UserEditInput Form { get; set; } = new();

    public IList<IdentityRole> AllRoles { get; set; } = [];

    public bool IsEditingSelf { get; set; }

    public class UserEditInput
    {
        [Required(ErrorMessage = "Укажите email")]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль не короче 6 символов")]
        [DataType(DataType.Password)]
        [Display(Name = "Новый пароль")]
        public string? NewPassword { get; set; }

        public List<string> SelectedRoles { get; set; } = [];
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (string.IsNullOrEmpty(Id))
            return NotFound();

        var user = await _userManager.FindByIdAsync(Id);
        if (user == null)
            return NotFound();

        IsEditingSelf = user.Id == _userManager.GetUserId(User);

        AllRoles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        var roles = await _userManager.GetRolesAsync(user);
        Form = new UserEditInput
        {
            Email = user.Email ?? "",
            SelectedRoles = roles.ToList()
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrEmpty(Id))
            return NotFound();

        var user = await _userManager.FindByIdAsync(Id);
        if (user == null)
            return NotFound();

        IsEditingSelf = user.Id == _userManager.GetUserId(User);

        AllRoles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();

        if (IsEditingSelf && !Form.SelectedRoles.Contains(IdentitySeed.AdminRole))
        {
            ModelState.AddModelError(string.Empty,
                "Нельзя снять с себя роль администратора. Снять права можно только у другого пользователя.");
            return Page();
        }

        if (!ModelState.IsValid)
            return Page();

        user.Email = Form.Email;
        user.UserName = Form.Email;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            foreach (var e in updateResult.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            return Page();
        }

        if (!string.IsNullOrWhiteSpace(Form.NewPassword))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passResult = await _userManager.ResetPasswordAsync(user, token, Form.NewPassword);
            if (!passResult.Succeeded)
            {
                foreach (var e in passResult.Errors)
                    ModelState.AddModelError(nameof(Form.NewPassword), e.Description);
                return Page();
            }
        }

        var current = await _userManager.GetRolesAsync(user);
        var toRemove = current.Except(Form.SelectedRoles).ToList();
        var toAdd = Form.SelectedRoles.Except(current).ToList();
        foreach (var r in toRemove)
            await _userManager.RemoveFromRoleAsync(user, r);
        foreach (var r in toAdd)
        {
            if (await _roleManager.RoleExistsAsync(r))
                await _userManager.AddToRoleAsync(user, r);
        }

        return RedirectToPage("Index");
    }
}
