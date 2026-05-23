using System.Collections.Generic;

namespace FORK.Models
{
    /// <summary>
    /// Represents an item available on the restaurant's menu.
    /// </summary>
    public class MenuItem
    {
        public int MenuItemID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public int CategoryID { get; set; }
        public int CurrentStockQuantity { get; set; }

        /// <summary>
        /// Used for soft-deletes. If false, the item should not be shown on the menu.
        /// </summary>
        public bool IsActive { get; set; }

        public List<CustomizationOption> AllowedOptions { get; set; } = new List<CustomizationOption>();
    }
}
