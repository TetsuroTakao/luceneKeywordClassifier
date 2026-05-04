using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureServices((hostContext, services) =>
    {
        services.AddSingleton<CleansingUserInquery>();
    });
var app =  builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var cleanser = services.GetRequiredService<CleansingUserInquery>();
    string questionText = "MicrosoftのアーキテクチャでAIエージェントを実装する方法を教えてください。"; // modify this line
    List<string> keywords = cleanser.GenerateKeywords(questionText);
    keywords.ForEach(Console.WriteLine);
}
await app.RunAsync();

