using System.Net;
using System.Net.Http.Json;

namespace PortfolioApi.Tests;

public class AuthorizationTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;
    private readonly AuthenticatedTestClientFactory _users;

    public AuthorizationTests(PortfolioApiFactory factory)
    {
        _factory = factory;
        _users = new AuthenticatedTestClientFactory(factory);
    }

    [Fact]
    public async Task GetRoutes_ArePublic()
    {
        // Arrange
        using var editor = await _users.CreateAsync("Editor");
        var projectId = await CreateProjectAsync(editor);
        var blogpostId = await CreateBlogpostAsync(editor);
        using var anonymous = _factory.CreateClient();

        // Act
        using var projectsResponse = await anonymous.GetAsync("/api/projects");
        var projects = await projectsResponse.Content.ReadFromJsonAsync<List<ProjectResponseDto>>();
        using var projectResponse = await anonymous.GetAsync($"/api/projects/{projectId}");
        using var blogpostsResponse = await anonymous.GetAsync("/api/blogposts");
        var blogposts = await blogpostsResponse.Content.ReadFromJsonAsync<List<BlogpostResponseDto>>();
        using var blogpostResponse = await anonymous.GetAsync($"/api/blogposts/{blogpostId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, projectsResponse.StatusCode);
        Assert.Contains(projects!, project => project.Id == projectId);
        Assert.Equal(HttpStatusCode.OK, projectResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, blogpostsResponse.StatusCode);
        Assert.Contains(blogposts!, blogpost => blogpost.Id == blogpostId);
        Assert.Equal(HttpStatusCode.OK, blogpostResponse.StatusCode);
    }

    [Fact]
    public async Task WriteRoutes_WithoutLoginReturnUnauthorized()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act and Assert
        await AssertWriteRoutesHaveStatusAsync(client, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task WriteRoutes_AsGastReturnForbidden()
    {
        // Arrange
        using var client = await _users.CreateAsync("Gast");

        // Act and Assert
        await AssertWriteRoutesHaveStatusAsync(client, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task WriteRoutes_AsAdminAreAllowed()
    {
        // Arrange
        using var client = await _users.CreateAsync("Admin");

        // Act
        var projectId = await CreateProjectAsync(client);
        using var updateProject = await client.PutAsJsonAsync(
            $"/api/projects/{projectId}",
            ProjectRequest("Bijgewerkt project"));
        using var deleteProject = await client.DeleteAsync($"/api/projects/{projectId}");

        var blogpostId = await CreateBlogpostAsync(client);
        using var updateBlogpost = await client.PutAsJsonAsync(
            $"/api/blogposts/{blogpostId}",
            BlogpostRequest("Bijgewerkte blogpost"));
        using var deleteBlogpost = await client.DeleteAsync($"/api/blogposts/{blogpostId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, updateProject.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleteProject.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updateBlogpost.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleteBlogpost.StatusCode);
    }

    private static async Task AssertWriteRoutesHaveStatusAsync(
        HttpClient client,
        HttpStatusCode expectedStatus)
    {
        AssertStatus(
            await client.PostAsJsonAsync("/api/projects", ProjectRequest("Testproject")),
            expectedStatus);
        AssertStatus(
            await client.PutAsJsonAsync("/api/projects/1", ProjectRequest("Testproject")),
            expectedStatus);
        AssertStatus(await client.DeleteAsync("/api/projects/1"), expectedStatus);

        AssertStatus(
            await client.PostAsJsonAsync("/api/blogposts", BlogpostRequest("Testblogpost")),
            expectedStatus);
        AssertStatus(
            await client.PutAsJsonAsync("/api/blogposts/1", BlogpostRequest("Testblogpost")),
            expectedStatus);
        AssertStatus(await client.DeleteAsync("/api/blogposts/1"), expectedStatus);
    }

    private static void AssertStatus(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus)
    {
        using (response)
        {
            Assert.Equal(expectedStatus, response.StatusCode);
        }
    }

    private static async Task<int> CreateProjectAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/projects",
            ProjectRequest("Project voor autorisatietest"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var project = await response.Content.ReadFromJsonAsync<ProjectResponseDto>();
        Assert.NotNull(project);
        return project!.Id;
    }

    private static async Task<int> CreateBlogpostAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/blogposts",
            BlogpostRequest("Blogpost voor autorisatietest"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var blogpost = await response.Content.ReadFromJsonAsync<BlogpostResponseDto>();
        Assert.NotNull(blogpost);
        return blogpost!.Id;
    }

    private static object ProjectRequest(string title)
    {
        return new
        {
            titel = title,
            beschrijving = "Testbeschrijving",
            categorie = "Test",
            gitHubUrl = "https://example.test/project",
            datum = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
    }

    private static object BlogpostRequest(string title)
    {
        return new
        {
            titel = title,
            inhoud = "Testinhoud",
            publicatiedatum = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
    }
}
