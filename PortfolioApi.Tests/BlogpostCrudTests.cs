using System.Net;
using System.Net.Http.Json;

namespace PortfolioApi.Tests;

public class BlogpostCrudTests : IClassFixture<PortfolioApiFactory>
{
    private readonly AuthenticatedTestClientFactory _users;

    public BlogpostCrudTests(PortfolioApiFactory factory)
    {
        _users = new AuthenticatedTestClientFactory(factory);
    }

    [Fact]
    public async Task GetAll_ReturnsCreatedBlogpost()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        var created = await CreateBlogpostAsync(client, "Lijsttest");

        // Act
        using var response = await client.GetAsync("/api/blogposts");
        var blogposts = await response.Content.ReadFromJsonAsync<List<BlogpostResponseDto>>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(blogposts);
        Assert.Contains(blogposts, blogpost => blogpost.Id == created.Id);
    }

    [Fact]
    public async Task GetById_ReturnsBlogpost()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        var created = await CreateBlogpostAsync(client, "Detailtest");

        // Act
        using var response = await client.GetAsync($"/api/blogposts/{created.Id}");
        var blogpost = await response.Content.ReadFromJsonAsync<BlogpostResponseDto>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(blogpost);
        Assert.Equal("Detailtest", blogpost!.Titel);
    }

    [Fact]
    public async Task Create_PersistsBlogpost()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        const string title = "Nieuwe blogpost";

        // Act
        var created = await CreateBlogpostAsync(client, title);
        using var response = await client.GetAsync($"/api/blogposts/{created.Id}");
        var persisted = await response.Content.ReadFromJsonAsync<BlogpostResponseDto>();

        // Assert
        Assert.NotNull(persisted);
        Assert.Equal(title, persisted!.Titel);
    }

    [Fact]
    public async Task Update_ChangesStoredBlogpost()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        var created = await CreateBlogpostAsync(client, "Oude titel");

        // Act
        using var updateResponse = await client.PutAsJsonAsync(
            $"/api/blogposts/{created.Id}",
            BlogpostRequest("Nieuwe titel", "Bijgewerkte inhoud"));

        using var getResponse = await client.GetAsync($"/api/blogposts/{created.Id}");
        var updated = await getResponse.Content.ReadFromJsonAsync<BlogpostResponseDto>();

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal("Nieuwe titel", updated!.Titel);
        Assert.Equal("Bijgewerkte inhoud", updated.Inhoud);
    }

    [Fact]
    public async Task Update_MissingBlogpostReturnsNotFound()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");

        // Act
        using var response = await client.PutAsJsonAsync(
            "/api/blogposts/2147483647",
            BlogpostRequest("Niet bestaand", "Testinhoud"));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesBlogpost()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        var created = await CreateBlogpostAsync(client, "Te verwijderen");

        // Act
        using var deleteResponse = await client.DeleteAsync($"/api/blogposts/{created.Id}");
        using var getResponse = await client.GetAsync($"/api/blogposts/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_MissingBlogpostReturnsNotFound()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");

        // Act
        using var response = await client.DeleteAsync("/api/blogposts/2147483647");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<BlogpostResponseDto> CreateBlogpostAsync(
        HttpClient client,
        string title)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/blogposts",
            BlogpostRequest(title, "Testinhoud"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<BlogpostResponseDto>();
        Assert.NotNull(created);
        return created!;
    }

    private static object BlogpostRequest(string title, string content)
    {
        return new
        {
            titel = title,
            inhoud = content,
            publicatiedatum = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
    }
}