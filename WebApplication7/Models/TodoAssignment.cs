namespace WebApplication7.Models;

public class TodoAssignment
{
    public int Id { get; set; }
    public int TodoItemId { get; set; }
    public int AssignedToUserId { get; set; }
    public DateTime AssignedAt { get; set; }
    
    public TodoItem TodoItem { get; set; } = null!;
}
