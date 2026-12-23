using TaskFlow.Workspaces;
using TaskFlow.Workspaces.Contracts;
using static TaskFlow.Workspaces.Contracts.WorkspaceRole;

namespace TaskFlow.UnitTests;

public class RolePolicyTests
{
    private static readonly (WorkspaceRole Actor, WorkspaceRole Role)[] Allowed =
    [
        (Owner, Admin), (Owner, Member), (Owner, Viewer),
        (Admin, Member), (Admin, Viewer),
    ];

    public static TheoryData<WorkspaceRole, WorkspaceRole> EveryPair() =>
        [.. from actor in Enum.GetValues<WorkspaceRole>() from role in Enum.GetValues<WorkspaceRole>() select (actor, role)];

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void Only_owners_and_admins_manage_roles_below_their_own(WorkspaceRole actor, WorkspaceRole role)
    {
        Assert.Equal(Allowed.Contains((actor, role)), RolePolicy.CanManage(actor, role));
    }
}
