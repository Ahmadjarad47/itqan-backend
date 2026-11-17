using Erp101.Domain.People;

namespace Erp101.Domain.UnitTests.People;

public sealed class EmployeeTests
{
    private static Employee NewEmployee() => Employee.Create(
        " أحمد الخطيب ", "فني قص ليزر", "Ahmad@Factory.example", "AHMAD@FACTORY.EXAMPLE", Guid.CreateVersion7(), Guid.CreateVersion7());

    [Fact]
    public void Email_is_also_the_sign_in_name()
    {
        var employee = NewEmployee();

        Assert.Equal("أحمد الخطيب", employee.Name);
        Assert.Equal("Ahmad@Factory.example", employee.UserName);
        Assert.Equal("AHMAD@FACTORY.EXAMPLE", employee.NormalizedUserName);
        Assert.True(employee.IsActive);
        Assert.True(employee.LockoutEnabled);
        Assert.Equal(7, employee.Id.Version);
    }

    [Fact]
    public void Cannot_deactivate_yourself_R5()
    {
        var employee = NewEmployee();

        var result = employee.Deactivate(currentUserId: employee.Id);

        Assert.Equal(EmployeeErrors.CannotDeactivateSelf, result.Error);
        Assert.True(employee.IsActive);
    }

    [Fact]
    public void Someone_else_can_deactivate_an_employee()
    {
        var employee = NewEmployee();

        Assert.True(employee.Deactivate(currentUserId: Guid.CreateVersion7()).IsSuccess);
        Assert.False(employee.IsActive);
    }

    [Theory]
    // isAdminNow, staysAdmin, staysActive, otherActiveAdmins, allowed
    [InlineData(true, false, true, 0, false)]   // last admin moved to another role
    [InlineData(true, true, false, 0, false)]   // last admin deactivated
    [InlineData(true, false, true, 1, true)]    // another active admin remains
    [InlineData(true, true, true, 0, true)]     // still admin and active (e.g. name change)
    [InlineData(false, false, false, 0, true)]  // not an admin at all
    public void The_last_active_administrator_must_remain_R4(bool isAdminNow, bool staysAdmin, bool staysActive, int others, bool allowed)
    {
        var result = NewEmployee().EnsureNotLastAdministrator(isAdminNow, staysAdmin, staysActive, others);

        Assert.Equal(allowed, result.IsSuccess);
        if (!allowed)
        {
            Assert.Equal(EmployeeErrors.LastActiveAdministrator, result.Error);
        }
    }

    [Fact]
    public void An_inactive_administrator_is_not_counted_as_the_last_one()
    {
        var employee = NewEmployee();
        employee.Deactivate(Guid.CreateVersion7());

        Assert.True(employee.EnsureNotLastAdministrator(true, false, false, 0).IsSuccess);
    }

    [Fact]
    public void Password_set_by_an_administrator_must_be_changed()
    {
        var employee = NewEmployee();

        employee.PasswordSetByAdministrator();
        Assert.True(employee.MustChangePassword);

        employee.PasswordChangedByOwner();
        Assert.False(employee.MustChangePassword);
    }
}
