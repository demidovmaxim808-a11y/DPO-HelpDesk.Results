using HelpDesk.Results.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Linq;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Environment.EnvironmentName = "Development";

builder.Services.AddSingleton<ITicketRepository, InMemoryTicketRepository>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/error/exception");
}

app.UseStatusCodePagesWithReExecute("/error/status/{0}");

// Главная
app.MapGet("/", async (HttpContext context) =>
{
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.WriteAsync(@"
<!DOCTYPE html>
<html>
<head><title>HelpDesk.Results</title><meta charset='UTF-8'></head>
<body>
<h1>HelpDesk.Results</h1>
<a href='/about/text'>/about/text</a><br/>
<a href='/about/content'>/about/content</a><br/>
<a href='/api/tickets'>/api/tickets</a><br/>
<a href='/api/tickets/1'>/api/tickets/1</a><br/>
<a href='/api/tickets/999'>/api/tickets/999</a><br/>
<a href='/api/tickets/create?title=Printer&amp;priority=2'>/api/tickets/create (OK)</a><br/>
<a href='/api/tickets/create?priority=2'>/api/tickets/create (400)</a><br/>
<a href='/status/unauthorized'>/status/unauthorized</a><br/>
<a href='/status/forbidden'>/status/forbidden</a><br/>
<a href='/status/custom/418'>/status/custom/418</a><br/>
<a href='/redirect/old-tickets'>/redirect/old-tickets</a><br/>
<a href='/redirect/ticket/1'>/redirect/ticket/1</a><br/>
<a href='/files/readme'>/files/readme</a><br/>
<a href='/throw'>/throw</a><br/>
<a href='/unknown'>/unknown</a><br/>
<a href='/api/tickets/search?status=Open'>/api/tickets/search</a><br/>
<a href='/html/tickets'>/html/tickets</a>
</body>
</html>", Encoding.UTF8);
});

// about/text - ИСПРАВЛЕНО (теперь без иероглифов)
app.MapGet("/about/text", async (HttpContext context) =>
{
    context.Response.ContentType = "text/plain; charset=utf-8";
    await context.Response.WriteAsync("HelpDesk.Results — учебный сервис", Encoding.UTF8);
});

// about/content
app.MapGet("/about/content", async (HttpContext context) =>
{
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.WriteAsync("<p>HelpDesk.Results — обработка заявок</p>", Encoding.UTF8);
});

// api/tickets
app.MapGet("/api/tickets", async (HttpContext context, ITicketRepository repo) =>
{
    var tickets = repo.GetAll();
    context.Response.ContentType = "application/json; charset=utf-8";
    await context.Response.WriteAsJsonAsync(tickets);
});

// api/tickets/{id}
app.MapGet("/api/tickets/{id:int}", async (HttpContext context, ITicketRepository repo, int id) =>
{
    var ticket = repo.GetById(id);
    context.Response.ContentType = "application/json; charset=utf-8";
    if (ticket is null)
    {
        context.Response.StatusCode = 404;
        await context.Response.WriteAsJsonAsync(new { message = $"Ticket {id} not found" });
    }
    else
    {
        await context.Response.WriteAsJsonAsync(ticket);
    }
});

// api/tickets/create
app.MapGet("/api/tickets/create", async (HttpContext context, ITicketRepository repo) =>
{
    var title = context.Request.Query["title"].ToString();
    var priorityStr = context.Request.Query["priority"].ToString();
    
    if (string.IsNullOrWhiteSpace(title))
    {
        context.Response.StatusCode = 400;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new { error = "Title is required" });
        return;
    }
    
    if (!int.TryParse(priorityStr, out int priority))
    {
        priority = 1;
    }
    
    var ticket = repo.Create(title, priority);
    context.Response.StatusCode = 201;
    context.Response.ContentType = "application/json; charset=utf-8";
    await context.Response.WriteAsJsonAsync(ticket);
});

// status/unauthorized
app.MapGet("/status/unauthorized", (HttpContext context) =>
{
    context.Response.StatusCode = 401;
    return Task.CompletedTask;
});

// status/forbidden
app.MapGet("/status/forbidden", (HttpContext context) =>
{
    context.Response.StatusCode = 403;
    return Task.CompletedTask;
});

// status/custom/418
app.MapGet("/status/custom/418", (HttpContext context) =>
{
    context.Response.StatusCode = 418;
    return Task.CompletedTask;
});

// redirect/old-tickets
app.MapGet("/redirect/old-tickets", (HttpContext context) =>
{
    context.Response.Redirect("/api/tickets");
    return Task.CompletedTask;
});

// redirect/ticket/1
app.MapGet("/redirect/ticket/{id:int}", (HttpContext context, int id) =>
{
    context.Response.Redirect($"/api/tickets/{id}");
    return Task.CompletedTask;
});

// files/readme
app.MapGet("/files/readme", async (HttpContext context) =>
{
    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "files", "readme.txt");
    if (File.Exists(filePath))
    {
        var bytes = await File.ReadAllBytesAsync(filePath);
        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.Headers.ContentDisposition = "attachment; filename=readme.txt";
        await context.Response.Body.WriteAsync(bytes);
    }
    else
    {
        context.Response.StatusCode = 404;
    }
});

// throw
app.MapGet("/throw", (HttpContext context) =>
{
    throw new InvalidOperationException("Тестовое исключение");
});

// error/exception
app.MapGet("/error/exception", async (HttpContext context) =>
{
    context.Response.StatusCode = 500;
    context.Response.ContentType = "application/json; charset=utf-8";
    await context.Response.WriteAsJsonAsync(new { message = "Внутренняя ошибка сервера" });
});

// error/status/{code}
app.MapGet("/error/status/{code:int}", async (HttpContext context, int code) =>
{
    string message = "HTTP ошибка";
    if (code == 404) message = "Ресурс не найден";
    if (code == 401) message = "Не авторизован";
    if (code == 403) message = "Доступ запрещён";
    
    context.Response.StatusCode = code;
    context.Response.ContentType = "application/json; charset=utf-8";
    await context.Response.WriteAsJsonAsync(new { status = code, message = message });
});

// api/tickets/search
app.MapGet("/api/tickets/search", async (HttpContext context, ITicketRepository repo) =>
{
    var status = context.Request.Query["status"].ToString();
    var result = repo.GetAll().AsEnumerable();
    
    if (!string.IsNullOrEmpty(status))
    {
        result = result.Where(t => t.Status.Equals(status, StringComparison.OrdinalIgnoreCase));
    }
    
    context.Response.ContentType = "application/json; charset=utf-8";
    if (result.Any())
    {
        await context.Response.WriteAsJsonAsync(result);
    }
    else
    {
        context.Response.StatusCode = 204;
    }
});

// html/tickets
app.MapGet("/html/tickets", async (HttpContext context, ITicketRepository repo) =>
{
    var tickets = repo.GetAll();
    var html = @"<!DOCTYPE html>
<html>
<head><meta charset='UTF-8'><title>Заявки</title></head>
<body>
<table border='1'>
<tr><th>ID</th><th>Title</th><th>Status</th><th>Priority</th><th>CreatedAt</th></tr>";
    
    foreach (var t in tickets)
    {
        html += $"<tr><td>{t.Id}</td><td>{t.Title}</td><td>{t.Status}</td><td>{t.Priority}</td><td>{t.CreatedAt}</td></tr>";
    }
    
    html += @"</table>
</body>
</html>";
    
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.WriteAsync(html, Encoding.UTF8);
});

app.Run();