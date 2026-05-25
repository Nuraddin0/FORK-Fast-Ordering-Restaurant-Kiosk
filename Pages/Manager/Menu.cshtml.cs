using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FORK.Models;
using FORK.Repositories;

namespace FORK.Pages.Manager
{
    [Authorize(Roles = "Manager")]
    public class MenuModel : PageModel
    {
        private readonly IMenuItemRepository _menuItemRepository;

        public MenuModel(IMenuItemRepository menuItemRepository)
        {
            _menuItemRepository = menuItemRepository;
        }

        public List<MenuItem> MenuItems { get; set; } = new();

        public void OnGet()
        {
            MenuItems = _menuItemRepository.GetAllMenuItemsAdmin();
        }

        public IActionResult OnPostUpdateItem(int editItemId, decimal editPrice, int editStock, bool editIsActive)
        {
            _menuItemRepository.UpdateMenuItemAdmin(editItemId, editPrice, editStock, editIsActive);
            return RedirectToPage();
        }
    }
}