using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DishDrop.Web.Areas.Identity.Pages.Account.Manage
{
    // Email is read-only in this slice, including the inherited Identity UI route.
    [Authorize]
    public class EmailModel : PageModel
    {
        public IActionResult OnGet()
        {
            return RedirectToPage("./Index");
        }

        public IActionResult OnPost()
        {
            return StatusCode(StatusCodes.Status405MethodNotAllowed);
        }

        public IActionResult OnPostChangeEmail()
        {
            return StatusCode(StatusCodes.Status405MethodNotAllowed);
        }

        public IActionResult OnPostSendVerificationEmail()
        {
            return StatusCode(StatusCodes.Status405MethodNotAllowed);
        }
    }
}
