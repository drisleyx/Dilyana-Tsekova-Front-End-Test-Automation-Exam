using System.Text.Json.Serialization;

namespace ExamPrep.DTO
{
    public class ApiResponseDTO
    {
        [JsonPropertyName("msg")]
        public string? Msg { get; set; }

        [JsonPropertyName("FoodId")]
        public string? FoodId { get; set; }
    }
}
