using System.Collections.Generic;
using System.Text.Json;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;
using FORK.Models;
using FORK.Repositories; 

namespace FORK.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IMenuItemRepository _menuItemRepository;

        // The property that will hold the menu items for the frontend to render
        public List<MenuItem> MenuItems { get; set; } = new();


        public IndexModel(IMenuItemRepository menuItemRepository)
        {
            _menuItemRepository = menuItemRepository;
        }

        public void OnGet()
        {
            // Fetch the active, in-stock menu items when the page loads
            MenuItems = _menuItemRepository.GetActiveMenu();
        }

        public IActionResult OnGetItemDetails(int id)
        {
            var item = _menuItemRepository.GetMenuItemWithOptions(id);
            if (item == null)
            {
                return NotFound();
            }
            return new JsonResult(item);
        }

        public IActionResult OnPostAddToCart(int menuItemId, List<string> selectedFlags)
        {
            // 1. Fetch item from database
            var item = _menuItemRepository.GetMenuItemById(menuItemId);
            if (item == null)
            {
                return RedirectToPage(); // Item not found or out of stock
            }

            // 2. Read current cart from Session
            List<CartItem> cart = new List<CartItem>();
            var cartJson = HttpContext.Session.GetString("Cart");
            if (!string.IsNullOrEmpty(cartJson))
            {
                cart = JsonSerializer.Deserialize<List<CartItem>>(cartJson);
            }

            string flagsToSave = selectedFlags != null && selectedFlags.Any() ? string.Join(", ", selectedFlags) : null;

            // Check if adding this item exceeds available stock
            // Note: We check stock globally for the item, but group cart items that share identical flags
            int totalCurrentQuantityInCart = cart.Where(c => c.MenuItemID == menuItemId).Sum(c => c.Quantity);

            if ((totalCurrentQuantityInCart + 1) > item.CurrentStockQuantity)
            {
                TempData["ErrorMessage"] = $"Sorry, we only have {item.CurrentStockQuantity} of {item.Name} left!";
                return RedirectToPage();
            }

            var existingItem = cart.FirstOrDefault(c => c.MenuItemID == menuItemId && c.CustomizationFlags == flagsToSave);

            // 3. Add or Update cart item
            if (existingItem != null)
            {
                existingItem.Quantity += 1;
            }
            else
            {
                cart.Add(new CartItem
                {
                    MenuItemID = item.MenuItemID,
                    Name = item.Name,
                    Price = item.Price,
                    Quantity = 1,
                    CustomizationFlags = flagsToSave
                });
            }

            // 4. Save cart back to Session
            var updatedCartJson = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString("Cart", updatedCartJson);

            // 5. Provide Partial JSON payload detailing latest collection properties
            return new JsonResult(new { success = true, currentSum = cart.Sum(c => c.Quantity) });
        }
    }
}
