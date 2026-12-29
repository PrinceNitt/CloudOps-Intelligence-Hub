using CloudOps.Application;
using CloudOps.Application.Interfaces;
using CloudOps.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CloudOps.Tests.Application;

public class CloudOpsServiceTests
{
    [Fact]
    public void GetServiceName_ReturnsCloudOpsIntelligenceHub()
    {
        // Arrange
        ICloudOpsService service = new CloudOpsService();

        // Act
        var result = service.GetServiceName();

        // Assert
        Assert.Equal("CloudOps Intelligence Hub", result);
    }

    [Fact]
    public void AddApplicationServices_ReturnsServiceCollection()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddApplicationServices();

        // Assert
        Assert.Same(services, result);
    }
}
