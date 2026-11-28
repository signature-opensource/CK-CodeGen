using CK.Core;

namespace CK.CodeGen;

/// <summary>
/// Provides extension methods to <see cref="ITypeDefinerScope"/>.
/// </summary>
public static class TypeDefinerExtensions
{
    /// <summary>
    /// Creates a <see cref="ITypeScope"/> inside this scope.
    /// Its name is automatically extracted from the header that may contain the
    /// opening curly brace '{' or not (in such case it is automatically appended).
    /// </summary>
    /// <param name="this">This scope.</param>
    /// <param name="header">The header of the type. Must not be null.</param>
    /// <returns>The new type scope.</returns>
    public static ITypeScope CreateType( this ITypeDefinerScope @this, string header )
    {
        Throw.CheckNotNullArgument( header );
        Throw.CheckNotNullArgument( @this );
        return @this.CreateType( t => t.Append( header ) );
    }

    /// <summary>
    /// Finds an existing <see cref="ITypeScope"/> previously created with <see cref="CreateType"/>
    /// and logs an error if not found.
    /// </summary>
    /// <param name="this">This scope.</param>
    /// <param name="monitor">The monitor to use when <paramref name="name"/> is not found.</param>
    /// <param name="name">The name of the type to find.</param>
    /// <returns>The type or null if not found.</returns>
    public static ITypeScope? FindRequiredType( this ITypeDefinerScope @this, IActivityMonitor monitor, string name )
    {
        Throw.CheckNotNullArgument( @this );
        var t = @this.FindType( name );
        if( t == null )
        {
            monitor.Error( $"Unable to find the generated '{name}' type." );
        }
        return t;
    }

}
