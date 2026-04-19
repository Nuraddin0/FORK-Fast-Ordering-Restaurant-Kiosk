using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace FORK.Pages
{
    public class SuccessModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public int OrderId { get; set; }

        public IActionResult OnGet(int orderId)
        {
            if (orderId <= 0)
            {
                return RedirectToPage("/Index");
            }
            OrderId = orderId;
            return Page();
        }
    }
}
