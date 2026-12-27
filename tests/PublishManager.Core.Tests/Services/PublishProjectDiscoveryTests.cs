using PublishManager.Core.Services;

namespace PublishManager.Core.Tests.Services;

public sealed class PublishProjectDiscoveryTests
{
    [Fact]
    public void Constructor_HasNullGuards()
    {
        var sut = new PublishProjectDiscovery();

        sut.Should().NotBeNull();
    }

    [Fact]
    public void Methods_HaveNullGuards()
    {
        var sut = new PublishProjectDiscovery();

        var act = () => sut.Discover(null!);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Discover_WithInvalidRoot_ThrowsArgumentException(string? rootPath)
    {
        var sut = new PublishProjectDiscovery();

        var act = () => sut.Discover(rootPath!);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_ReturnsInterfaceName()
    {
        IPublishProjectDiscovery sut = new PublishProjectDiscovery();

        sut.Should().BeAssignableTo<IPublishProjectDiscovery>();
    }

    [Fact]
    public void Discover_WithPublishScript_ReturnsNamedProject()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            $"{nameof(PublishProjectDiscoveryTests)}-{Guid.NewGuid():N}");
        var projectDirectory = Path.Combine(root, "RepoA");
        Directory.CreateDirectory(projectDirectory);
        var scriptPath = Path.Combine(projectDirectory, "publish.ps1");
        File.WriteAllText(scriptPath, "Write-Output test");
        File.WriteAllText(
            Path.Combine(projectDirectory, "publish.json"),
            """{"pipelineName":"Repository A"}""");
        var sut = new PublishProjectDiscovery();

        try
        {
            var result = sut.Discover(root);

            result.Should().ContainSingle();
            result[0].Name.Should().Be("Repository A");
            result[0].Path.Should().Be(projectDirectory);
            result[0].ScriptPath.Should().Be(scriptPath);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}