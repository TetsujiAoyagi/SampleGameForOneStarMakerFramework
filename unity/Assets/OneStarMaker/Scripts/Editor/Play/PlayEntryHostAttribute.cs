#nullable enable

using System;

namespace OneStarMaker.Editor.Play
{
    /// <summary>Registers the project's Play entry provider in its Editor assembly.</summary>
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
    public sealed class PlayEntryHostAttribute : Attribute
    {
        public PlayEntryHostAttribute(Type providerType)
        {
            if (providerType == null) throw new ArgumentNullException(nameof(providerType));
        }
    }

    public interface IPlayEntryHostProvider
    {
        PlayEntryHostDefinition CreateDefinition();
    }
}
