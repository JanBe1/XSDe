using XSDe.Components;
using XSDe.Configuration;
using XSDe.Services.BackgroundServices;
using XSDe.Services.ButtonHandlingServices;
using XSDe.Services.ButtonMappingServices;
using XSDe.Services.Executors;
using XSDe.Services.InputDrivers;
using XSDe.Services.InputDrivers.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddSingleton<ButtonEventDetector>();
builder.Services.AddSingleton<IActionExecutor, ActionExecutor>();
builder.Services.AddSingleton<IMappingService, JustAHardcodedListMappingService>();
builder.Services.AddSingleton<IInputDriver, XInputDriver>();
builder.Services.AddHostedService<XInputDeckService>();
builder.Services
    .AddOptions<InputOptions>()
    .BindConfiguration(InputOptions.SectionName)
    .Validate(
        options => options.LongPressThreshold > TimeSpan.Zero && options.LongPressThreshold <= TimeSpan.FromSeconds(5),
        "Input:LongPressThreshold must be > 00:00:00 and <= 00:00:05")
    .ValidateOnStart();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
