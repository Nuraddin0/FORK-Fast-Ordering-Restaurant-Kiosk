using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using FORK.Models;
using FORK.Repositories;

namespace FORK.Pages
{
    public class SuccessModel : PageModel
    {
        private readonly OrderRepository _orderRepository;

        public SuccessModel(OrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        [BindProperty(SupportsGet = true)]
        public int OrderId { get; set; }

        public Order CurrentOrder { get; set; }

        public IActionResult OnGet(int orderId)
        {
            if (orderId <= 0)
            {
                return RedirectToPage("/Index");
            }
            OrderId = orderId;

            CurrentOrder = _orderRepository.GetOrderById(orderId);
            if (CurrentOrder == null)
            {
                return RedirectToPage("/Index");
            }

            return Page();
        }
    }
}
