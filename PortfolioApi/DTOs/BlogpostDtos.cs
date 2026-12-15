using System.ComponentModel.DataAnnotations;

public class BlogpostResponseDto
{
    public int Id { get; set; }
    public string Titel { get; set; } = string.Empty;
    public string Inhoud { get; set; } = string.Empty;
    public DateTime Publicatiedatum { get; set; }
}

public class CreateBlogpostDto
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Titel { get; set; } = string.Empty;

    [Required]
    public string Inhoud { get; set; } = string.Empty;

    public DateTime Publicatiedatum { get; set; }
}

public class UpdateBlogpostDto
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Titel { get; set; } = string.Empty;

    [Required]
    public string Inhoud { get; set; } = string.Empty;

    public DateTime Publicatiedatum { get; set; }
}
