#nullable enable

using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace OSM.UnityNullAnalyzer
{
    internal static class UnityObjectType
    {
        internal static INamedTypeSymbol? Resolve(Compilation compilation)
        {
            INamedTypeSymbol? unityObject = null;
            foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
            {
                if (assembly.Name != "UnityEngine.CoreModule")
                    continue;

                var candidate = assembly.GetTypeByMetadataName("UnityEngine.Object");
                if (candidate == null)
                    continue;
                if (unityObject != null && !SymbolEqualityComparer.Default.Equals(unityObject, candidate))
                    return null;

                unityObject = candidate;
            }

            return unityObject;
        }

        internal static bool Matches(ITypeSymbol type, INamedTypeSymbol unityObject)
        {
            if (type is ITypeParameterSymbol parameter)
                return MatchesConstraint(parameter, unityObject, new HashSet<ITypeParameterSymbol>(SymbolEqualityComparer.Default));

            for (var current = type; current != null && current.TypeKind != TypeKind.Error; current = current.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(current, unityObject))
                    return true;
            }

            return false;
        }

        private static bool MatchesConstraint(
            ITypeParameterSymbol parameter, INamedTypeSymbol unityObject, HashSet<ITypeParameterSymbol> visited)
        {
            // Incomplete source can contain cycles in generic constraints.
            if (!visited.Add(parameter))
                return false;

            foreach (var constraint in parameter.ConstraintTypes)
            {
                var matches = constraint is ITypeParameterSymbol other
                    ? MatchesConstraint(other, unityObject, visited)
                    : Matches(constraint, unityObject);
                if (matches)
                    return true;
            }

            return false;
        }
    }
}
