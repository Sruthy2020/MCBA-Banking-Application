using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using FluentAssertions;

public static class VmValidationHelper
{
    public static List<ValidationResult> Validate(object vm, bool allProps = true)
    {
        //arrange...build a validation context for the viewmodel...
        var ctx = new ValidationContext(vm);
        var results = new List<ValidationResult>();

        //act...run data annotations validation...
        Validator.TryValidateObject(vm, ctx, results, validateAllProperties: allProps);

        //return...collected errors (empty means valid)...
        return results;
    }

    public static void ShouldBeValid(object vm)
        //assert...handy shortcut to assert empty error list...
        => Validate(vm).Should().BeEmpty();

    public static void ShouldHaveErrorFor(this List<ValidationResult> results, string memberName)
        //assert...there must be at least one error bound to this member...
        => results.Any(r => r.MemberNames.Contains(memberName))
              .Should().BeTrue($"expected validation error for {memberName}");
}
