using System.Collections.Generic;
using System.Threading.Tasks;
using FORK.Models;

namespace FORK.Repositories
{
    public interface IOrderRepository
    {
        Task PlaceOrder(Order newOrder, List<OrderDetail> orderDetails);
        List<Order> GetActiveOrders();
        void UpdateOrderStatus(int orderId, string newState);
        int CalculateEstimatedWaitTime(List<CartItem> incomingCart = null);
        DashboardStats GetDashboardStats();
        Order GetOrderById(int orderId);
    }
}