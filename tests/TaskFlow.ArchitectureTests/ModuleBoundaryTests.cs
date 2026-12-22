namespace TaskFlow.ArchitectureTests;

public class ModuleBoundaryTests
{
    [Fact]
    public void Modules_in_this_repository_respect_their_boundaries()
    {
        var projects = ModuleReferences.ReadRepository();

        Assert.Contains(projects, p => p.Name == "TaskFlow.Identity");
        Assert.Empty(ModuleReferences.FindViolations(projects));
    }

    [Theory]
    [InlineData("TaskFlow.Projects", "TaskFlow.Identity")]
    [InlineData("TaskFlow.Projects", "TaskFlow.Api")]
    [InlineData("TaskFlow.Projects.Contracts", "TaskFlow.Projects")]
    [InlineData("TaskFlow.Projects.Contracts", "TaskFlow.Identity")]
    [InlineData("TaskFlow.SharedKernel", "TaskFlow.Identity.Contracts")]
    public void A_forbidden_reference_is_reported(string from, string to)
    {
        var violation = Assert.Single(ModuleReferences.FindViolations([new Project(from, [to])]));

        Assert.Equal($"{from} must not reference {to}", violation);
    }

    [Theory]
    [InlineData("TaskFlow.Projects", "TaskFlow.Projects.Contracts")]
    [InlineData("TaskFlow.Projects", "TaskFlow.Identity.Contracts")]
    [InlineData("TaskFlow.Projects", "TaskFlow.SharedKernel")]
    [InlineData("TaskFlow.Projects.Contracts", "TaskFlow.SharedKernel")]
    public void An_allowed_reference_is_accepted(string from, string to)
    {
        Assert.Empty(ModuleReferences.FindViolations([new Project(from, [to])]));
    }
}
