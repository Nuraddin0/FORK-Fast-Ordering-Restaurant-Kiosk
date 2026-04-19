namespace FORK.Models
{
    /// <summary>
    /// Represents a master order record.
    /// </summary>
    public class Order
    {
        public int OrderID { get; set; }
        public DateTime OrderTimestamp { get; set; }
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// States: Pending, Preparing, Ready, Completed
        /// </summary>
        public string CurrentState { get; set; }

        /// <summary>
        /// Wait time in minutes
        /// </summary>
        public int? EstimatedWaitTime { get; set; }
    }
}
