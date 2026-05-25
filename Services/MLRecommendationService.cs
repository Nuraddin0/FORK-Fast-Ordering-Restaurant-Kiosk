using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using FORK.Models;
using FORK.Repositories;

namespace FORK.Services
{
    public class MLRecommendationService : IMLRecommendationService
    {
        private readonly HttpClient _httpClient;
        private readonly IMenuItemRepository _menuItemRepository;
        private readonly ILogger<MLRecommendationService> _logger;

        public MLRecommendationService(HttpClient httpClient, IMenuItemRepository menuItemRepository, ILogger<MLRecommendationService> logger)
        {
            _httpClient = httpClient;
            _menuItemRepository = menuItemRepository;
            _logger = logger;
        }

        public async Task<List<MenuItem>> GetRecommendationsAsync(List<int> cartItemIds)
        {
            var recommendations = new List<MenuItem>();

            try
            {
                var requestPayload = new RecommendationRequest
                {
                    ItemIds = cartItemIds
                };

                var content = new StringContent(JsonSerializer.Serialize(requestPayload), Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync("/recommend", content);

                response.EnsureSuccessStatusCode();

                var responseBody = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<RecommendationResponse>(responseBody);

                if (result != null && result.Status == "success" && result.RecommendedItemIds != null)
                {
                    foreach (var id in result.RecommendedItemIds)
                    {
                        var item = _menuItemRepository.GetMenuItemById(id);
                        if (item != null)
                        {
                            recommendations.Add(item);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve ML recommendations from Python FastAPI Service.");
            }

            return recommendations;
        }

        // Private DTOs for explicit schema conformity wrapping
        private class RecommendationRequest
        {
            [JsonPropertyName("item_ids")]
            public List<int> ItemIds { get; set; } = new List<int>();
        }

        private class RecommendationResponse
        {
            [JsonPropertyName("status")]
            public string Status { get; set; }

            [JsonPropertyName("recommended_item_ids")]
            public List<int> RecommendedItemIds { get; set; } = new List<int>();
        }
    }
}