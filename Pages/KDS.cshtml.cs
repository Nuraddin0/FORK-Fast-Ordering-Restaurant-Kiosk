using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FORK.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace FORK.Pages
{
    [Authorize(Roles = "Manager,Kitchen")]
    public class KDSModel : PageModel
    {
        private readonly IOrderRepository _orderRepository;

        public KDSModel(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public void OnGet()
        {
            // Initial page load, logic happens via fetch
        }

        public IActionResult OnGetActiveOrders()
        {
            var activeOrders = _orderRepository.GetActiveOrders().Select(o => new {
                orderID = o.OrderID,
                orderTimestamp = o.OrderTimestamp.ToString("yyyy-MM-ddTHH:mm:ss"),
                totalAmount = o.TotalAmount,
                currentState = o.CurrentState,
                estimatedWaitTime = o.EstimatedWaitTime,
                details = o.Details.Select(d => new {
                    orderDetailID = d.OrderDetailID,
                    menuItemID = d.MenuItemID,
                    quantity = d.Quantity,
                    unitSnapshotPrice = d.UnitSnapshotPrice,
                    customizationFlags = d.CustomizationFlags,
                    itemName = d.ItemName
                })
            });
            return new JsonResult(activeOrders);
        }

        public IActionResult OnPostChangeStatus([FromForm] int orderId, [FromForm] string newState)
        {
            _orderRepository.UpdateOrderStatus(orderId, newState);
            return new JsonResult(new { success = true });
        }
    }
}
