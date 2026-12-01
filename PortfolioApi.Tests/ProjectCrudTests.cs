using System.Net;
using System.Net.Http.Json;

namespace PortfolioApi.Tests;

public class ProjectCrudTests : IClassFixture<PortfolioApiFactory>
{
    private readonly AuthenticatedTestClientFactory _users;

    public ProjectCrudTests(PortfolioApiFactory factory)
    {
        _users = new AuthenticatedTestClientFactory(factory);
    }

    [Fact]
    public async Task GetAll_ReturnsCreatedProject()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        var created = await CreateProjectAsync(client, "Lijsttest");

        // Act
        using var response = await client.GetAsync("/api/projects");
        var projects = await response.Content.ReadFromJsonAsync<List<ProjectResponseDto>>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(projects);
        Assert.Contains(projects, project => project.Id == created.Id);
    }

    [Fact]
    public async Task GetById_ReturnsProject()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        var created = await CreateProjectAsync(client, "Detailtest");

        // Act
        using var response = await client.GetAsync($"/api/projects/{created.Id}");
        var project = await response.Content.ReadFromJsonAsync<ProjectResponseDto>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(project);
        Assert.Equal("Detailtest", project!.Titel);
    }

    [Fact]
    public async Task Create_PersistsProject()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        const string title = "Nieuw project";

        // Act
        var created = await CreateProjectAsync(client, title);
        using var response = await client.GetAsync($"/api/projects/{created.Id}");
        var persisted = await response.Content.ReadFromJsonAsync<ProjectResponseDto>();

        // Assert
        Assert.NotNull(persisted);
        Assert.Equal(title, persisted!.Titel);
    }

    [Fact]
    public async Task Update_ChangesStoredProject()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        var created = await CreateProjectAsync(client, "Oude titel");

        // Act
        using var updateResponse = await client.PutAsJsonAsync(
            $"/api/projects/{created.Id}",
            ProjectRequest("Nieuwe titel", "Bijgewerkte beschrijving"));

        using var getResponse = await client.GetAsync($"/api/projects/{created.Id}");
        var updated = await getResponse.Content.ReadFromJsonAsync<ProjectResponseDto>();

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal("Nieuwe titel", updated!.Titel);
        Assert.Equal("Bijgewerkte beschrijving", updated.Beschrijving);
    }

    [Fact]
    public async Task Update_MissingProjectReturnsNotFound()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");

        // Act
        using var response = await client.PutAsJsonAsync(
            "/api/projects/2147483647",
            ProjectRequest("Niet bestaand", "Testbeschrijving"));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesProject()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");
        var created = await CreateProjectAsync(client, "Te verwijderen");

        // Act
        using var deleteResponse = await client.DeleteAsync($"/api/projects/{created.Id}");
        using var getResponse = await client.GetAsync($"/api/projects/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_MissingProjectReturnsNotFound()
    {
        // Arrange
        using var client = await _users.CreateAsync("Editor");

        // Act
        using var response = await client.DeleteAsync("/api/projects/2147483647");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<ProjectResponseDto> CreateProjectAsync(
        HttpClient client,
        string title)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/projects",
            ProjectRequest(title, "Testbeschrijving"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<ProjectResponseDto>();
        Assert.NotNull(created);
        return created!;
    }

    private static object ProjectRequest(string title, string description)
    {
        return new
        {
            titel = title,
            beschrijving = description,
            categorie = "Test",
            gitHubUrl = "https://example.test/project",
            datum = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
    }
}