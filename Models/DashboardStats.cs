using System.Collections.Generic;

namespace FORK.Models
{
    public class DashboardStats
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public List<TopProduct> TopProducts { get; set; } = new List<TopProduct>();
    }
}