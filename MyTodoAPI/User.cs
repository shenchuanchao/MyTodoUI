namespace MyTodoAPI
{
    // 定义用户模型
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Password { get; set; } // 实际项目中应存储哈希值
        public string Role { get; set; } // 角色：Admin, User
    }

    // 模拟数据库用户
    public static class UserStore
    {
        public static List<User> Users = new List<User>
    {
        new User { Username = "admin", Password = "123456", Role = "Admin" },
        new User { Username = "gangzi", Password = "123456", Role = "User" }
    };
    }
}
