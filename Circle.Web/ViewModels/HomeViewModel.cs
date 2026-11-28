namespace Circle.Web.ViewModels;

public class HomeViewModel
{
    public List<Post> Posts { get; set; } = new();
    public int Page { get; set; } = 1;
    public bool HasMore { get; set; }
}