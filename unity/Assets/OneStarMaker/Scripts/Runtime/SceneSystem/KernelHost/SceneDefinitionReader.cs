#nullable enable

using System;
using System.Collections.Generic;
using OneStarMaker.Runtime.AssetDescriptions;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// 登録された Scene の定義を検査し、寿命の中核が使う表を作る。何を正しい定義とするか、番号の順、<see cref="LoadType"/> と子の種類の
    /// 対応は、ここだけが決める。状態を持たず、いつ読むか・読んだ結果をいつまで使うかは、呼び手（<see cref="SceneKernelHost"/>）が決める。
    /// </summary>
    internal static class SceneDefinitionReader
    {
        /// <summary>登録された定義を全部読む。読めなければ例外を投げ、途中までの結果を渡さない。</summary>
        /// <exception cref="InvalidOperationException">親の鎖に循環が在る。message に、循環した identity が親の向きに並ぶ。</exception>
        internal static SceneDefinitions Read(SceneResourceMap map)
        {
            // 表作りは親へ再帰するので、循環の検査を先に済ませる。
            ThrowIfParentsFormCycle(map);
            return ReadTable(map);
        }

        /// <summary><see cref="LoadType"/> に対応する子の種類。呼んだ時点の値を読む（親の一覧に在るかは見ない）。</summary>
        internal static KernelChildKind KindOfLoadType(SceneResource resource) => resource.LoadType switch
        {
            LoadType.NecessaryAlways => KernelChildKind.Required,
            LoadType.IncrementalAlways => KernelChildKind.Incremental,
            _ => KernelChildKind.OnDemand,
        };

        /// <summary>
        /// 親の定義が循環していれば投げる。循環は Unity ごと落とすので、表を作る前に、登録された全部について済ませる。
        /// 登録済みの名前を飛ばす表作りの中で行うと、同じ identity の別の SceneResource を挟む循環を、登録の順によって見落とす。
        /// 比べるのも object でなく identity である。1 つでも在れば全部の要求を拒む（壊れた定義の一部だけで動き出さない）。
        /// </summary>
        private static void ThrowIfParentsFormCycle(SceneResourceMap map)
        {
            var chain = new List<string>();
            foreach (SceneResource registered in map.RegisteredResources)
            {
                chain.Clear();
                for (SceneResource? current = registered; current != null; current = current.Parent)
                {
                    string identity = current.Identity;
                    int first = chain.FindIndex(known => string.Equals(known, identity, StringComparison.Ordinal));
                    chain.Add(identity);
                    if (first >= 0)
                    {
                        throw new InvalidOperationException(
                            "The parents of the scene definitions form a cycle: "
                            + string.Join(" → ", chain.GetRange(first, chain.Count - first))
                            + ". No scene can be added until the parents are fixed.");
                    }
                }
            }
        }

        /// <summary>定義の表を作る。親の鎖に循環が無い事を、先に確かめておく事（ここは親へ再帰する）。</summary>
        private static SceneDefinitions ReadTable(SceneResourceMap map)
        {
            var names = new Dictionary<string, int>(StringComparer.Ordinal);
            var resources = new List<SceneResource>();
            var definitions = new List<KernelDefinition>();
            foreach (SceneResource resource in map.RegisteredResources)
            {
                Visit(resource);
            }

            return new SceneDefinitions(names, resources, new KernelDefinitions(definitions));

            // 親を先に並べる。SceneResource は UnityEngine.Object なので、破棄済みを通さない。
            void Visit(SceneResource resource)
            {
                if (resource == null || names.ContainsKey(resource.Identity))
                {
                    return;
                }

                SceneResource? parent = resource.Parent;
                if (parent != null)
                {
                    Visit(parent);
                }

                names.Add(resource.Identity, definitions.Count);
                resources.Add(resource);
                definitions.Add(new KernelDefinition(
                    resource.Identity, parent != null ? parent.Identity : null, KindOf(resource, parent)));
            }
        }

        private static KernelChildKind KindOf(SceneResource resource, SceneResource? parent)
        {
            if (parent == null)
            {
                return KernelChildKind.Root;
            }

            // 親の一覧に無い子は、自動では作らない。
            foreach (SceneResource child in parent.Children)
            {
                if (child == resource)
                {
                    return KindOfLoadType(resource);
                }
            }

            return KernelChildKind.OnDemand;
        }
    }

    /// <summary>
    /// 読めた Scene の定義。作った後は変わらない。名前の番号は、<see cref="ResourceOf"/> と <see cref="Kernel"/> で同じ Scene を指す
    /// （別々に持つと、片方だけを置き換えて番号がずれる誤りが書けるので、1 つの object にする）。
    /// </summary>
    internal sealed class SceneDefinitions
    {
        private readonly Dictionary<string, int> _names;
        private readonly List<SceneResource> _resources;

        internal SceneDefinitions(Dictionary<string, int> names, List<SceneResource> resources, KernelDefinitions kernel)
        {
            _names = names;
            _resources = resources;
            Kernel = kernel;
        }

        /// <summary>中核へ渡す定義の木。</summary>
        internal KernelDefinitions Kernel { get; }

        internal bool TryGetName(string identity, out int name) => _names.TryGetValue(identity, out name);

        internal SceneResource ResourceOf(int name) => _resources[name];
    }
}
