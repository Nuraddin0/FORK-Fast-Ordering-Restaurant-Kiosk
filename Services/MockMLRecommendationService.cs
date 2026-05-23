using System.Collections.Generic;
using System.Threading.Tasks;
using FORK.Models;
using FORK.Repositories;

namespace FORK.Services
{
    public class MockMLRecommendationService : IMLRecommendationService
    {
        private readonly MenuItemRepository _menuItemRepository;

        public MockMLRecommendationService(MenuItemRepository menuItemRepository)
        {
            _menuItemRepository = menuItemRepository;
        }

        public async Task<List<MenuItem>> GetRecommendationsAsync(List<int> cartItemIds)
        {
            // Simulate ML engine processing delay
            await Task.Delay(500);

            var recommendations = new List<MenuItem>();

            // The requested IDs: 7 (Orta Patates) and 12 (Coca-Cola)
            int[] suggestedIds = new[] { 7, 12 };

            foreach (var id in suggestedIds)
            {
                var item = _menuItemRepository.GetMenuItemById(id);
                if (item != null)
                {
                    recommendations.Add(item);
                }
            }

            // Fallback in case IDs 7 and 12 don't exist yet (using IDs 2 and 3 from the early seed script)
            if (recommendations.Count == 0)
            {
                var fallback2 = _menuItemRepository.GetMenuItemById(2);
                if (fallback2 != null) recommendations.Add(fallback2);

                var fallback3 = _menuItemRepository.GetMenuItemById(3);
                if (fallback3 != null) recommendations.Add(fallback3);
            }

            return recommendations;
        }
    }
}
