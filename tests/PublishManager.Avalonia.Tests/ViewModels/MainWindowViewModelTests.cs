using PublishManager.Avalonia.ViewModels;
using PublishManager.Core.Models;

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
        sut.Projects.Add(new PublishProject(
            "Repository",
            @"C:\repo",
            @"C:\repo\publish.ps1"));

        sut.SetAllSelected(true);

        sut.Projects.Should().OnlyContain(project => project.IsSelected);
    }
}