using System.Collections.Generic;
using System.Threading.Tasks;
using FORK.Models;

namespace FORK.Services
{
    public interface IMLRecommendationService
    {
        Task<List<MenuItem>> GetRecommendationsAsync(List<int> cartItemIds);
    }
}
