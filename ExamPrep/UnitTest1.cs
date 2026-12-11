
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;
using ExamPrep.DTO;

namespace ExamPrep
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:81/";
        private const string Email = "didid";
        private const string Password = "didi1234";

        private static RestClient client = null!;
        private static string? lastCreatedFoodId;

        [OneTimeSetUp]
        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);

            var loginRequest = new RestRequest(
                "/api/User/Authentication",
                Method.Post);

            loginRequest.AddJsonBody(new
            {
                userName = Email,
                password = Password
            });

            RestResponse loginResponse =
                await loginClient.ExecuteAsync(loginRequest);

            Console.WriteLine("========== AUTHENTICATION ==========");
            Console.WriteLine($"Status Code: {loginResponse.StatusCode}");
            Console.WriteLine($"Response: {loginResponse.Content}");
            Console.WriteLine($"Error: {loginResponse.ErrorMessage}");
            Console.WriteLine("====================================");

            Assert.That(
                loginResponse.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                $"Authentication failed: {loginResponse.Content}");

            Assert.That(
                loginResponse.Content,
                Is.Not.Null.And.Not.Empty);

            using JsonDocument document =
                JsonDocument.Parse(loginResponse.Content!);

            string? token = document.RootElement
                .GetProperty("accessToken")
                .GetString();

            Assert.That(
                token,
                Is.Not.Null.And.Not.Empty);

            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token!)
            });

            loginClient.Dispose();
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        // 1.3 Create a New Food with Required Fields

        [Test, Order(1)]
        public async Task CreateFood_WithRequiredFields_ShouldSucceed()
        {
            var request = new RestRequest(
                "/api/Food/Create",
                Method.Post);

            request.AddJsonBody(new FoodDTO
            {
                Name = "Test food",
                Description = "Food created by an automated test."
            });

            RestResponse response =
                await client.ExecuteAsync(request);

            Console.WriteLine($"Create response: {response.Content}");

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.Created),
                response.Content);

            Assert.That(
                response.Content,
                Is.Not.Null.And.Not.Empty);

            using JsonDocument document =
                JsonDocument.Parse(response.Content!);

            Assert.That(
                document.RootElement.TryGetProperty(
                    "foodId",
                    out JsonElement foodId),
                Is.True,
                "Response does not contain foodId.");

            lastCreatedFoodId = foodId.ToString();

            Assert.That(
                lastCreatedFoodId,
                Is.Not.Null.And.Not.Empty);
        }

        // 1.4 Edit the Title of the Food that You Created

        [Test, Order(2)]
        public async Task EditCreatedFood_ShouldSucceed()
        {
            Assert.That(
                lastCreatedFoodId,
                Is.Not.Null.And.Not.Empty);

            var request = new RestRequest(
                $"/api/Food/Edit/{lastCreatedFoodId}",
                Method.Patch);

            request.AddHeader(
                "Content-Type",
                "application/json-patch+json");

            request.AddJsonBody(new[]
            {
                new
                {
                    op = "replace",
                    path = "/name",
                    value = "Edited test food"
                }
            });

            RestResponse<ApiResponseDTO> response =
                await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(
                response.Data!.Msg,
                Is.EqualTo("Successfully edited"));
        }

        // 1.5 Get All Foods

        [Test, Order(3)]
        public async Task GetAllFoods_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest(
                "/api/Food/All",
                Method.Get);

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(
                response.Content,
                Is.Not.Null.And.Not.Empty);

            using JsonDocument document =
                JsonDocument.Parse(response.Content!);

            JsonElement foods = document.RootElement;

            Assert.That(
                foods.ValueKind,
                Is.EqualTo(JsonValueKind.Array));

            Assert.That(
                foods.GetArrayLength(),
                Is.GreaterThan(0));
        }

        // 1.6 Delete the Food that You Edited

        [Test, Order(4)]
        public async Task DeleteEditedFood_ShouldSucceed()
        {
            Assert.That(
                lastCreatedFoodId,
                Is.Not.Null.And.Not.Empty);

            var request = new RestRequest(
                $"/api/Food/Delete/{lastCreatedFoodId}",
                Method.Delete);

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(
                response.Content,
                Does.Contain("Deleted successfully!"));
        }

        // 1.7 Create Food Without Required Fields

        [Test, Order(5)]
        public async Task CreateFood_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest(
                "/api/Food/Create",
                Method.Post);

            request.AddJsonBody(new FoodDTO
            {
                Name = "",
                Description = ""
            });

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest),
                response.Content);
        }

        // 1.8 Edit a Non-existing Food

        [Test, Order(6)]
        public async Task EditNonExistingFood_ShouldReturnNotFound()
        {
            var request = new RestRequest(
                "/api/Food/Edit/112233",
                Method.Patch);

            request.AddHeader(
                "Content-Type",
                "application/json-patch+json");

            request.AddJsonBody(new[]
            {
                new
                {
                    op = "replace",
                    path = "/name",
                    value = "Edited non-existing food"
                }
            });

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.NotFound),
                response.Content);

            Assert.That(
                response.Content,
                Does.Contain("No food revues..."));
        }

        // 1.9 Delete a Non-existing Food

        [Test, Order(7)]
        public async Task DeleteNonExistingFood_ShouldReturnNotFound()
        {
            var request = new RestRequest(
                "/api/Food/Delete/112233",
                Method.Delete);

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.NotFound),
                response.Content);

            Assert.That(
                response.Content,
                Does.Contain("No food revues..."));
        }
    }
}
