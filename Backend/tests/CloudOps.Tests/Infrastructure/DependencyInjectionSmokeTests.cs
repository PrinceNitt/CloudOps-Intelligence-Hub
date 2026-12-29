using CloudOps.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CloudOps.Tests.Infrastructure;

public class DependencyInjectionSmokeTests
{
    [Fact]
    public void AddInfrastructureServices_ReturnsServiceCollection()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        // Act
        var result = services.AddInfrastructureServices(configuration);

        // Assert
        Assert.Same(services, result);
    }
}
