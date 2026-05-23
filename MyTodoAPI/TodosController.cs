using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MyTodoAPI
{
    [Route("api/[controller]")]
    [ApiController]
    public class TodosController : ControllerBase
    {
        private static List<TodoItem> _todos = new()
        {
            new TodoItem { Id = 1, Title = "学习 Blazor", IsDone = false },
            new TodoItem { Id = 2, Title = "写后端", IsDone = true }
        };

        [HttpGet]
        public IActionResult GetAll() => Ok(_todos);

        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var item = _todos.FirstOrDefault(t => t.Id == id);
            if (item == null) return NotFound();
            _todos.Remove(item);
            return NoContent();
        }

        [HttpPost]
        public IActionResult Create(TodoItem item)
        {
            item.Id = _todos.Max(t => t.Id) + 1;
            _todos.Add(item);
            return CreatedAtAction(nameof(GetAll), new { id = item.Id }, item);
        }
    }






    public class TodoItem
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public bool IsDone { get; set; }
    }

}
