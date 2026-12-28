using Monitoring.DemoSeeder;

if (args.Length != 1)
{
    Console.Error.WriteLine("Specify a new database path inside ./demo-data/.");
    return 1;
}

try
{
    await DemoGenerator.CreateAsync(Environment.CurrentDirectory, args[0]);
    Console.WriteLine("Demo database created. Use the configured bootstrap account to access it.");
    return 0;
}
catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
