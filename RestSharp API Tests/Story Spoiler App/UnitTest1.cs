using RestSharp;
using RestSharp.Authenticators;
using Story_Spoiler_App.DTO;
using System.Net;
using System.Text.Json;


namespace Story_Spoiler_App
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:100";
        private const string UserName = "H.Asenov";
        private const string Password = "asenov123";
        private static RestClient client = null;
        private static string? createdStoryId;

        [OneTimeSetUp]
        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new
            {
                userName = UserName,
                password = Password,
            });
            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication success");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is not null and not empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content);
            string token = document.RootElement.GetProperty("accessToken").GetString();

            Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is not null and not empty");

            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }
        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        [Test, Order(1)]
        public async Task CreateStorySpoiler_WithRequeriedFields_ShouldSucceded()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "New Story Spoiler.",
                Description = "Story spoiler created by automated unit test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), response.Content);

            var body = response.Data;

            Assert.That(body.StoryId, Is.Not.Null.And.Not.Empty, "StoryID is not null and not empty");

            Assert.That(body.Msg, Is.EqualTo("Successfully created!"));

            createdStoryId = body.StoryId;
        }

        [Test, Order(2)]
        public async Task EditStorySpoiler_ShouldSucceded()
        {
            var request = new RestRequest($"/api/Story/Edit/{createdStoryId}", Method.Put);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited test story",
                Description = "Story edited by an automated test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllStorySpoilers_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("/api/Story/All", Method.Get);
            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);

            using JsonDocument document = JsonDocument.Parse(response.Content!);
            Assert.That(document.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Array));
            Assert.That(document.RootElement.GetArrayLength(), Is.GreaterThan(0));
        }

        [Test, Order(4)]
        public async Task DeleteStorySpoilers_ShouldSucceded()
        {
            var request = new RestRequest($"/api/Story/Delete/{createdStoryId}", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Content, Does.Contain("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateStorySpoiler_WithoutRequeriedFields_ShouldFail()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "",
                Description = "",
                Url = ""
            });
            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
        }

        [Test, Order(6)]
        public async Task EditNonExistingStorySpoiler_ShouldFail()
        {
            var request = new RestRequest("/api/Story/Edit/non-existing-story-id", Method.Put);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Non-existing story",
                Description = "This story should not exist.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("No spoilers..."));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingStorySpoiler_ShouldFail()
        {
            var request = new RestRequest($"/api/Story/Delete/non-existing-story-id", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
            Assert.That(response.Content, Does.Contain("Unable to delete this story spoiler!"));
        }
    }
}