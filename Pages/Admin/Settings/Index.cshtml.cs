using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ktadmi.Pages.Admin.Settings;

[Authorize(Policy = "AdminOnly")]
public class IndexModel : PageModel
{
    public void OnGet()
    {
    }
}
