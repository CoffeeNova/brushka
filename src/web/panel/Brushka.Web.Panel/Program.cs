using Brushka.Web.Panel;
using Brushka.Web.Panel.Bootstrap;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddPanel(builder.HostEnvironment.BaseAddress);

await builder.Build().RunAsync();
