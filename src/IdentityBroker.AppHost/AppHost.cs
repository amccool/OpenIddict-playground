var builder = DistributedApplication.CreateBuilder(args);

// Identity Broker Server (OpenIddict)
// SQLite database will be configured directly in the Server project
var brokerServer = builder.AddProject<Projects.IdentityBroker_Server>("broker-server")
    .WithHttpsEndpoint(port: 5001, name: "https")
    .WithEnvironment("ASPNETCORE_URLS", "https://+:5001")
    .WithEnvironment("ConnectionStrings__DefaultConnection", "Data Source=identity-broker.db");

// Tenant 1 Web Application
var tenant1Web = builder.AddProject<Projects.IdentityBroker_Web>("tenant1-web")
    .WithReference(brokerServer)
    .WithHttpsEndpoint(port: 5101, name: "https")
    .WithEnvironment("ASPNETCORE_URLS", "https://+:5101")
    .WithEnvironment("TenantSubdomain", "tenant1")
    .WithEnvironment("BrokerAuthority", "https://broker.myapp.local:5001");

// Tenant 2 Web Application
var tenant2Web = builder.AddProject<Projects.IdentityBroker_Web>("tenant2-web")
    .WithReference(brokerServer)
    .WithHttpsEndpoint(port: 5102, name: "https")
    .WithEnvironment("ASPNETCORE_URLS", "https://+:5102")
    .WithEnvironment("TenantSubdomain", "tenant2")
    .WithEnvironment("BrokerAuthority", "https://broker.myapp.local:5001");

builder.Build().Run();
