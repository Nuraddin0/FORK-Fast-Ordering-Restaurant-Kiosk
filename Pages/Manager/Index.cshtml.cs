using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FORK.Repositories;
using FORK.Models;

namespace FORK.Pages.Manager
{
    [Authorize(Roles = "Manager")]
    public class IndexModel : PageModel
    {
        private readonly IOrderRepository _orderRepository;

        public IndexModel(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public DashboardStats Stats { get; set; } = new DashboardStats();

        public void OnGet()
        {
            Stats = _orderRepository.GetDashboardStats();
        }
    }
}