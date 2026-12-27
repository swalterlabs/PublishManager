using PublishManager.Avalonia.ViewModels;
using PublishManager.Core.Models;
using PublishManager.Core.Services;

namespace PublishManager.Avalonia.Tests.ViewModels;

public sealed class MainWindowViewModelTests
{
    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void Constructor_HasNullGuards(GuardClauseAssertion assertion)
    {
        assertion.Verify(typeof(MainWindowViewModel).GetConstructors());
    }

    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void Constructor_ReturnsInterfaceName(MainWindowViewModel sut)
    {
        sut.Should().NotBeNull();
    }

    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void Methods_HaveNullGuards(GuardClauseAssertion assertion)
    {
        assertion.Verify(typeof(MainWindowViewModel).GetMethods()
                                                    .Where(method => !method.IsAbstract
                                                                     & !method.Name.StartsWith("set_")
                                                                     & !method.Name.StartsWith("add_")
                                                                     & !method.Name.StartsWith("remove_")));
    }

    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void SetAllSelected_WithTrue_SelectsAllProjects(
        MainWindowViewModel sut)
    {
        sut.Projects.Add(new(
            "Repository",
            @"C:\repo",
            @"C:\repo\publish.ps1"));

        sut.SetAllSelected(true);

        sut.Projects.Should().OnlyContain(project => project.IsSelected);
    }

    [Fact]
    public async Task DiscoverAsync_WithSelfUpdateProject_EnablesSelfUpdate()
    {
        var repositoryRoot = CreateTemporaryRepository();
        var scriptsDirectory = Path.Combine(repositoryRoot, "scripts");
        Directory.CreateDirectory(scriptsDirectory);
        Directory.CreateDirectory(Path.Combine(
            repositoryRoot,
            "src",
            "PublishManager.Avalonia"));
        File.WriteAllText(Path.Combine(scriptsDirectory, "publish.ps1"), string.Empty);
        File.WriteAllText(Path.Combine(scriptsDirectory, "self-update.ps1"), string.Empty);
        File.WriteAllText(
            Path.Combine(repositoryRoot, "src", "PublishManager.Avalonia", "PublishManager.Avalonia.csproj"),
            string.Empty);

        try
        {
            var project = new PublishProject(
                "Publish Manager",
                scriptsDirectory,
                Path.Combine(scriptsDirectory, "publish.ps1"));
            var otherProject = new PublishProject(
                "Other project",
                Path.Combine(repositoryRoot, "other"),
                Path.Combine(repositoryRoot, "other", "publish.ps1"));
            var sut = await DiscoverProjectsAsync(repositoryRoot, project, otherProject);

            sut.CanSelfUpdate.Should().BeTrue();
            sut.SelfUpdateProject.Should().BeSameAs(project);
            sut.ProjectCountText.Should().Be("Publish all (1)");
        }
        finally
        {
            Directory.Delete(repositoryRoot, recursive: true);
        }
    }

    [Fact]
    public async Task DiscoverAsync_WithoutSelfUpdateHelper_DisablesSelfUpdate()
    {
        var repositoryRoot = CreateTemporaryRepository();
        var scriptsDirectory = Path.Combine(repositoryRoot, "scripts");
        Directory.CreateDirectory(scriptsDirectory);
        File.WriteAllText(Path.Combine(scriptsDirectory, "publish.ps1"), string.Empty);

        try
        {
            var project = new PublishProject(
                "Publish Manager",
                scriptsDirectory,
                Path.Combine(scriptsDirectory, "publish.ps1"));
            var sut = await DiscoverProjectsAsync(repositoryRoot, project);

            sut.CanSelfUpdate.Should().BeFalse();
            sut.SelfUpdateProject.Should().BeNull();
            sut.ProjectCountText.Should().Be("Publish all (1)");
        }
        finally
        {
            Directory.Delete(repositoryRoot, recursive: true);
        }
    }

    private static async Task<MainWindowViewModel> DiscoverProjectsAsync(
        string repositoryRoot,
        params PublishProject[] projects)
    {
        var discovery = Substitute.For<IPublishProjectDiscovery>();
        discovery.Discover(repositoryRoot).Returns(projects);

        var sut = new MainWindowViewModel(
                      discovery,
                      Substitute.For<IPublishRunHistoryReader>(),
                      Substitute.For<IPublishScriptRunner>(),
                      Substitute.For<IPublishLogService>())
                  {
                      RootPath = repositoryRoot
                  };

        await sut.DiscoverAsync();
        return sut;
    }

    private static string CreateTemporaryRepository()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"{nameof(MainWindowViewModelTests)}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}