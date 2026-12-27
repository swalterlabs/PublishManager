using System.ComponentModel;
using PublishManager.Core.Models;

namespace PublishManager.Core.Tests.Models;

public sealed class PublishProjectTests
{
    [Fact]
    public void Constructor_HasNullGuards()
    {
        var nameAct = () => new PublishProject(null!, @"C:\repo", @"C:\repo\publish.ps1");
        var pathAct = () => new PublishProject("Repository", null!, @"C:\repo\publish.ps1");
        var scriptAct = () => new PublishProject("Repository", @"C:\repo", null!);

        nameAct.Should().Throw<ArgumentException>();
        pathAct.Should().Throw<ArgumentException>();
        scriptAct.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_ReturnsInterfaceName()
    {
        var sut = new PublishProject(
            "Repository",
            @"C:\repo",
            @"C:\repo\publish.ps1");

        sut.Should().BeAssignableTo<INotifyPropertyChanged>();
    }

    [Fact]
    public void Methods_HaveNullGuards()
    {
        var sut = new PublishProject(
            "Repository",
            @"C:\repo",
            @"C:\repo\publish.ps1");

        sut.Invoking(project => project.IsSelected = false).Should().NotThrow();
        sut.Invoking(project => project.Status = "Bereit").Should().NotThrow();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_WithInvalidName_ThrowsArgumentException(string? name)
    {
        var act = () => new PublishProject(name!, @"C:\repo", @"C:\repo\publish.ps1");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_WithValidValues_CreatesModel()
    {
        var sut = new PublishProject(
            "Repository",
            @"C:\repo",
            @"C:\repo\publish.ps1");

        sut.Name.Should().Be("Repository");
        sut.Path.Should().Be(@"C:\repo");
        sut.ScriptPath.Should().Be(@"C:\repo\publish.ps1");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IsSelected_WithChangedValue_RaisesPropertyChanged(bool isSelected)
    {
        var sut = new PublishProject(
            "Repository",
            @"C:\repo",
            @"C:\repo\publish.ps1");
        sut.IsSelected = !isSelected;
        var notifications = new List<string?>();
        sut.PropertyChanged += (_, args) => notifications.Add(args.PropertyName);

        sut.IsSelected = isSelected;

        notifications.Should().Contain(nameof(PublishProject.IsSelected));
    }

    [Fact]
    public void LastRunAt_WhenSet_UpdatesLastExecutionText()
    {
        var sut = new PublishProject(
            "Repository",
            @"C:\repo",
            @"C:\repo\publish.ps1");
        var runAt = new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);

        sut.LastRunStatus = "Succeeded";
        sut.LastRunAt = runAt;

        sut.LastRunStatus.Should().Be("Succeeded");
        sut.LastRunAt.Should().Be(runAt);
        sut.LastExecutionText.Should().NotBe("—");
    }
}