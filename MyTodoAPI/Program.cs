using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MyTodoAPI;

var builder = WebApplication.CreateBuilder(args);

// ========== 1. 注册 AppDbContext（使用内存数据库，便于测试）==========
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("TodoDb"));

// 注册认证服务
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // 配置 Token 验证参数
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = "MyTodoApp",
        ValidAudience = "MyTodoAppUsers",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("This_Is_A_Very_Secret_Key_For_JWT_2024!"))
    };
});

// 注册授权服务
builder.Services.AddAuthorization();

// Add services to the container.

var app = builder.Build();

// 可选：预填充数据
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (!db.Todos.Any())
    {
        db.Todos.AddRange(
            new Todo { Title = "学习 Blazor", IsDone = false },
            new Todo { Title = "测试 API", IsDone = true }
        );
        db.SaveChanges();
    }
}
// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

// 内存数据存储
var todos = new List<Todo>
{
    new Todo { Id = 1, Title = "学习 Blazor", IsDone = false },
    new Todo { Id = 2, Title = "测试 API", IsDone = true }
};


// GET /todos
//app.MapGet("/todos", () => todos);
// 只有带了有效 Token 才能访问
app.MapGet("/todos", async ([FromServices] AppDbContext db) =>
{
    return await db.Todos.ToListAsync();
}).RequireAuthorization();

// DELETE /todos/{id}
//app.MapDelete("/todos/{id}", (int id) =>
//{
//    var todo = todos.FirstOrDefault(t => t.Id == id);
//    if (todo == null) return Results.NotFound();
//    todos.Remove(todo);
//    return Results.NoContent();
//});
app.MapDelete("/todos/{id}", async ([FromServices] AppDbContext db, int id) =>
{
    var todo = await db.Todos.FindAsync(id);
    if (todo == null) return Results.NotFound();
    //todos.Remove(todo);
    return Results.NoContent();
}).RequireAuthorization(policy => policy.RequireRole("Admin"));


// POST /todos
app.MapPost("/todos", (Todo todo) =>
{
    todo.Id = todos.Max(t => t.Id) + 1;
    todos.Add(todo);
    return Results.Created($"/todos/{todo.Id}", todo);
});

app.MapPost("/login", (User login) =>
{
    // 1. 验证账号密码
    var user = UserStore.Users.FirstOrDefault(u => u.Username == login.Username && u.Password == login.Password);
    if (user == null)
    {
        return Results.Unauthorized(); // 401 未授权
    }

    // 2. 创建 Claims（声明） - 也就是 Payload 里要存的数据
    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Role, user.Role), // 存入角色，用于授权
        new Claim("MyCustomClaim", "SomeData") // 也可以存自定义数据
    };

    // 3. 生成签名密钥（实际项目中应从 appsettings.json 读取）
    // 密钥至少要 16 个字符
    var secretKey = "This_Is_A_Very_Secret_Key_For_JWT_2024!";
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    // 4. 生成 Token
    var token = new JwtSecurityToken(
        issuer: "MyTodoApp", // 签发者
        audience: "MyTodoAppUsers", // 接收者
        claims: claims,
        expires: DateTime.Now.AddHours(1), // 过期时间：1小时
        signingCredentials: creds
    );

    var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

    return Results.Ok(new { Token = tokenString });
});

app.UseAuthentication(); // 开启认证：识别身份
app.UseAuthorization();  // 开启授权：检查权限

app.Run();

internal record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}


public class Todo
{
    public int Id { get; set; }
    public string? Title { get; set; }
    public bool IsDone { get; set; }
}
