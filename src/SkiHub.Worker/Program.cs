using SkiHub.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<OrderNotificationWorker>();
await builder.Build().RunAsync();
