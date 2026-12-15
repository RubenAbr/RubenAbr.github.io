using System.ComponentModel.DataAnnotations;

public class ProjectResponseDto
{
    public int Id { get; set; }
    public string Titel { get; set; } = string.Empty;
    public string Beschrijving { get; set; } = string.Empty;
    public string Categorie { get; set; } = string.Empty;
    public string GitHubUrl { get; set; } = string.Empty;
    public DateTime Datum { get; set; }
}

public class CreateProjectDto
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Titel { get; set; } = string.Empty;

    [Required]
    public string Beschrijving { get; set; } = string.Empty;

    [Required]
    public string Categorie { get; set; } = string.Empty;

    public string GitHubUrl { get; set; } = string.Empty;

    public DateTime Datum { get; set; }
}

public class UpdateProjectDto
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Titel { get; set; } = string.Empty;

    [Required]
    public string Beschrijving { get; set; } = string.Empty;

    [Required]
    public string Categorie { get; set; } = string.Empty;

    public string GitHubUrl { get; set; } = string.Empty;

    public DateTime Datum { get; set; }
}
