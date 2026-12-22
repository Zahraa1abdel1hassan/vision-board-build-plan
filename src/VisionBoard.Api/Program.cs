using VisionBoard.Api.Configuration;
using VisionBoard.Api.Data;
using VisionBoard.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddClock(builder.Configuration, builder.Environment);
builder.Services.AddAuth(builder.Environment);
builder.Services.AddBoards();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    // Not in development: the redirect would send the browser away from the Angular dev server.
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
    app.MapOpenApi().AllowAnonymous();

app.MapControllers();

// Builds the EF model now. It takes seconds and would otherwise delay the first visitor.
using (var scope = app.Services.CreateScope())
    _ = scope.ServiceProvider.GetRequiredService<AppDbContext>().Model;

app.Run();
