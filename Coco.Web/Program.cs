using Coco.Contracts.Enums;
using Coco.Contracts.Serialization;
using Coco.Web.Services;
using Syncfusion.Blazor;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// builder.Services
//        .AddRazorComponents()
//        .AddInteractiveServerComponents();

builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

builder.Services.AddHttpClient();
builder.Services.AddSingleton<CocoApiService>();
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("CocoApi"));
builder.Services.AddSingleton<ApiHealthService>();
builder.Services.AddSingleton<SettingsService>();
builder.Services.AddSingleton<ConsoleService>();
builder.Services.AddSingleton<KanbanBoardService>();
builder.Services.AddSingleton<MarkdownService>();
builder.Services.AddSingleton<CocoPmExecutor>();
builder.Services.AddHostedService<CocoApiMonitorService>();
builder.Services.AddSyncfusionBlazor();

// Diagnostic hook: detect mismatched enum values in Web UI
SafeEnumConverter<Operation>.OnEnumMismatch += (enumName, rawValue) =>
{
    Console.WriteLine($"[WEB EnumMismatch] {enumName}: '{rawValue}'");
};

SafeEnumConverter<OperationStage>.OnEnumMismatch += (enumName, rawValue) =>
{
    Console.WriteLine($"[WEB EnumMismatch] {enumName}: '{rawValue}'");
};

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();


// using Coco.Web.Components;
// using Coco.Web.Services;
// using Microsoft.Extensions.Hosting;
//
// var builder = WebApplication.CreateBuilder(args);
//
// // Add services to the container.
// builder.Services
//        .AddRazorComponents()
//        .AddInteractiveServerComponents();
//
// builder.Services.AddHttpClient();
//
// builder.Services.AddScoped<CocoApiService>();
// builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("CocoApi"));
// builder.Services.AddScoped<ApiHealthService>();
//
// builder.Services.AddSingleton<SettingsService>(); 
// builder.Services.AddSingleton<ConsoleService>();
// builder.Services.AddSingleton<KanbanBoardService>();
// builder.Services.AddSingleton<MarkdownService>();
//
// builder.Services.AddHostedService<CocoApiMonitorService>();
//
// var app = builder.Build();
//
// using (var scope = app.Services.CreateScope())
// {
//     var settingsService = scope.ServiceProvider.GetRequiredService<SettingsService>();
//     await settingsService.LoadAsync();
// }
//
// if (!builder.Environment.IsDevelopment())
// {
//     app.UseExceptionHandler("/Error"
//                           , createScopeForErrors: true);
//     app.UseHsts();
// }
//
// app.UseHttpsRedirection();
//
//
// app.UseAntiforgery();
//
// app.MapStaticAssets();
// app.MapRazorComponents<App>()
//     .AddInteractiveServerRenderMode();
//
//
// app.Run();
