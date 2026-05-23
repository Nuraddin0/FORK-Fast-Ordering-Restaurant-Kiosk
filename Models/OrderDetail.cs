namespace FORK.Models
{
    /// <summary>
    /// Represents a single line item within an order.
    /// </summary>
    public class OrderDetail
    {
        public int OrderDetailID { get; set; }
        public int OrderID { get; set; }
        public int MenuItemID { get; set; }
        public int Quantity { get; set; }

        /// <summary>
        /// Captures the price of the item at the exact moment of checkout.
        /// </summary>
        public decimal UnitSnapshotPrice { get; set; }

        /// <summary>
        /// JSON or comma-separated string for special requests (e.g., "No Onions", "Extra Sauce")
        /// </summary>
        public string CustomizationFlags { get; set; }

        public string ItemName { get; set; }
    }
}
