using System.ComponentModel.DataAnnotations;
using ktadmi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ktadmi.Pages.Admin.Users;

[Authorize(Policy = "AdminOnly")]
public class CreateModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public CreateModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [BindProperty]
    public UserCreateInput Form { get; set; } = new();

    public IList<IdentityRole> AllRoles { get; set; } = [];

    public class UserCreateInput
    {
        [Required(ErrorMessage = "Укажите email")]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Укажите пароль")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль не короче 6 символов")]
        [DataType(DataType.Password)]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Подтвердите пароль")]
        [DataType(DataType.Password)]
        [Display(Name = "Подтверждение пароля")]
        [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают")]
        public string ConfirmPassword { get; set; } = "";

        public List<string> SelectedRoles { get; set; } = [];
    }

    public async Task OnGetAsync()
    {
        AllRoles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        AllRoles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        if (!ModelState.IsValid)
            return Page();

        var user = new ApplicationUser { UserName = Form.Email, Email = Form.Email, EmailConfirmed = true };
        var result = await _userManager.CreateAsync(user, Form.Password);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors)
                ModelState.AddModelError(string.Empty, err.Description);
            return Page();
        }

        foreach (var roleName in Form.SelectedRoles.Distinct())
        {
            if (await _roleManager.RoleExistsAsync(roleName))
                await _userManager.AddToRoleAsync(user, roleName);
        }

        return RedirectToPage("Index");
    }
}
