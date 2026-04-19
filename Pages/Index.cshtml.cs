using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FORK.Models;
using FORK.Repositories; 

namespace FORK.Pages
{
    public class IndexModel : PageModel
    {
        private readonly MenuItemRepository _menuItemRepository;

        // The property that will hold the menu items for the frontend to render
        public List<MenuItem> MenuItems { get; set; } = new();


        public IndexModel(MenuItemRepository menuItemRepository)
        {
            _menuItemRepository = menuItemRepository;
        }

        public void OnGet()
        {
            // Fetch the active, in-stock menu items when the page loads
            MenuItems = _menuItemRepository.GetActiveMenu();
        }
    }
}
