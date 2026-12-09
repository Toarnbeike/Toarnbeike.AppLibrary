using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Toarnbeike.AppLibrary.Extensions;

/// <summary>
/// Select assemblies to scan for implementations of services and open generic services.
/// </summary>
/// <remarks>
/// Expose on an extension of <see cref="IServiceCollection"/> to allow for fluent configuration of assemblies to scan for service implementations.
/// <code>
/// AddValidation(this IServiceCollection services, Action&lt;AssemblySelector&gt; options) {}
/// </code>
/// </remarks>
public class AssemblySelector
{
    private readonly HashSet<Assembly> _assemblies = [];

    /// <summary>
    /// Static factory method to select one or more assemblies in a selector.
    /// </summary>
    /// <param name="assemblies">The assemblies to initialize the selector with.</param>
    /// <returns>A new instance of an <see cref="AssemblySelector"/>, which can be used to add additional assemblies.</returns>
    public static AssemblySelector From(params Assembly[] assemblies)
    {
        var selector = new AssemblySelector();
        selector.FromAssemblies(assemblies);
        return selector;
    }

    /// <summary>
    /// Static factory method to select an assembly containing the specified type.
    /// </summary>
    /// <typeparam name="TType">The type whose containing assembly to initialize the selector with.</typeparam>
    /// <returns>A new instance of an <see cref="AssemblySelector"/>, which can be used to add additional assemblies.</returns>
    public static AssemblySelector FromContaining<TType>() where TType : class
    {
        var selector = new AssemblySelector();
        selector.FromAssemblyContaining<TType>();
        return selector;
    }

    /// <summary>
    /// Add a specific assembly to the list of assemblies to scan for implementations of services.
    /// </summary>
    /// <param name="assembly">The assembly to add.</param>
    /// <returns>The selector for fluent chaining.</returns>
    public AssemblySelector FromAssembly(Assembly assembly)
    {
        _assemblies.Add(assembly);
        return this;
    }

    /// <summary>
    /// Add a set of assemblies to the list of assemblies to scan for implementations of services.
    /// </summary>
    /// <param name="assemblies">The assemblies to add.</param>
    /// <returns>The selector for fluent chaining.</returns>
    public AssemblySelector FromAssemblies(params Assembly[] assemblies)
    {
        foreach (var assembly in assemblies)
        {
            _assemblies.Add(assembly);
        }
        return this;
    }

    /// <summary>
    /// Add the assembly of the specified type to the list of assemblies to scan for implementations of services.
    /// </summary>
    /// <typeparam name="TType">The type whose containing assembly to add.</typeparam>
    /// <returns>The selector for fluent chaining.</returns>
    public AssemblySelector FromAssemblyContaining<TType>() where TType : class
    {
        _assemblies.Add(typeof(TType).Assembly);
        return this;
    }

    /// <summary>
    /// Add the execution assembly (as defined by <c>Assembly.GetExecutingAssembly()</c>) to the list of assemblies to scan for implementations of services.
    /// </summary>
    /// <returns>The selector for fluent chaining.</returns>
    public AssemblySelector FromExecutingAssembly()
    {
        _assemblies.Add(Assembly.GetExecutingAssembly());
        return this;
    }

    /// <summary>
    /// Gets the collection of assemblies that have been selected for scanning.
    /// </summary>
    public IReadOnlyCollection<Assembly> Assemblies => _assemblies;
}
