// Presentation Layer (startup): only serves the static files in wwwroot; all data comes from the REST API at http://localhost:5080.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles(); // "/" -> /index.html
app.UseStaticFiles();  // serves wwwroot (HTML, CSS, JavaScript)

app.Run();
