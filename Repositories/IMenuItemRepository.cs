using System.Collections.Generic;
using FORK.Models;

namespace FORK.Repositories
{
    public interface IMenuItemRepository
    {
        List<MenuItem> GetActiveMenu();
        MenuItem GetMenuItemById(int id);
        MenuItem GetMenuItemWithOptions(int menuItemId);
        void SoftDeleteMenuItem(int id);
        void RestockItem(int id, int addedQuantity);
        List<MenuItem> GetAllMenuItemsAdmin();
        void UpdateMenuItemAdmin(int id, decimal newPrice, int newStock, bool isActive);
    }
}