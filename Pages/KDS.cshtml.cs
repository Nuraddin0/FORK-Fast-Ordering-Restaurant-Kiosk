using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FORK.Repositories;

namespace FORK.Pages
{
    public class KDSModel : PageModel
    {
        private readonly OrderRepository _orderRepository;

        public KDSModel(OrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public void OnGet()
        {
            // Initial page load, logic happens via fetch
        }

        public IActionResult OnGetActiveOrders()
        {
            var activeOrders = _orderRepository.GetActiveOrders();
            return new JsonResult(activeOrders);
        }

        public IActionResult OnPostChangeStatus([FromForm] int orderId, [FromForm] string newState)
        {
            _orderRepository.UpdateOrderStatus(orderId, newState);
            return new JsonResult(new { success = true });
        }
    }
}
