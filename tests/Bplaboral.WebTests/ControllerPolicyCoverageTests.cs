using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.WebTests;

/// <summary>
/// Static guard against fail-open controller actions: each action must be explicitly anonymous
/// or carry an explicit policy. This complements the runtime ExplicitPolicyMiddleware.
/// </summary>
public sealed class ControllerPolicyCoverageTests
{
    [Fact]
    public void Every_controller_action_is_anonymous_or_explicitly_policied()
    {
        Assembly webAssembly = typeof(Program).Assembly;
        Type[] controllers = webAssembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type)
                && !type.IsAbstract
                && type != typeof(Controller))
            .ToArray();

        Assert.NotEmpty(controllers);
        var failures = new List<string>();
        foreach (Type controller in controllers)
        {
            bool controllerAnonymous = controller.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
            foreach (MethodInfo action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                bool anonymous = controllerAnonymous
                    || action.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
                if (anonymous)
                {
                    continue;
                }

                AuthorizeAttribute[] authorize = controller.GetCustomAttributes<AuthorizeAttribute>()
                    .Concat(action.GetCustomAttributes<AuthorizeAttribute>())
                    .ToArray();
                if (!authorize.Any(attribute => !string.IsNullOrWhiteSpace(attribute.Policy)))
                {
                    failures.Add($"{controller.Name}.{action.Name}");
                }
            }
        }

        Assert.True(failures.Count == 0, $"Actions without an explicit policy: {string.Join(", ", failures)}");
    }
}