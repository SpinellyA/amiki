using Amiki.Modules.Clock;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Amiki;
using Amiki.Data;
using Amiki.Modules;
using Amiki.Modules.Amy;
using Amiki.Modules.Assistant;
using Amiki.Modules.Diary;
using Amiki.Modules.Finance;
using Amiki.Modules.Grades;
using Amiki.Modules.Ideas;
using Amiki.Modules.Inbox;
using Amiki.Modules.Pomodoro;
using Amiki.Modules.Review;
using Amiki.Modules.Tasks;
using Amiki.Modules.Wishlist;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddAmikiUi();
builder.Services.AddSingleton<IDeviceStorage, BrowserStorage>();

// The API serves this app, so it lives at the same address.
var http = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
builder.Services.AddSingleton(http);
builder.Services.AddSingleton<Viewing>();
builder.Services.AddSingleton<Api>();
builder.Services.AddSingleton<PeopleClient>();
builder.Services.AddSingleton<Session>();
builder.Services.AddSingleton<SyncQueue>();
builder.Services.AddSingleton<DataSync>();

builder.Services.AddSingleton<ModuleVisibility>();

// Modules. Each one registers its own services plus a ModuleInfo; the shell picks them up from DI.
builder.Services.AddAssistantModule();
builder.Services.AddInboxModule();
builder.Services.AddTasksModule();
builder.Services.AddClockModule();
builder.Services.AddIdeasModule();
builder.Services.AddFinanceModule();
builder.Services.AddWishlistModule();
builder.Services.AddGradesModule();
builder.Services.AddDiaryModule();
builder.Services.AddReviewModule();
builder.Services.AddPomodoroModule();
builder.Services.AddAmyModule();

var host = builder.Build();
// Before anything loads: if this tab is viewing someone's Amiki, every request says so.
host.Services.GetRequiredService<Viewing>().Apply(http);
await host.RunAsync();
