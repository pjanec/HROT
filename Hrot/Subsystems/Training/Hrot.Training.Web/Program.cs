using Hrot.Training.Contracts;
using Hrot.Training.Http;
using Hrot.Training.Web;
using Hrot.Training.Web.Shared;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// WA-1: the pages reach the service ONLY through the one client, same origin as the host that served them.
builder.Services.AddSingleton<IInstructorService>(_ => new HttpTrainingServiceClient(new Uri(builder.HostEnvironment.BaseAddress), new HttpClient()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<InstructorState>();
builder.Services.AddMudServices();

await builder.Build().RunAsync();
