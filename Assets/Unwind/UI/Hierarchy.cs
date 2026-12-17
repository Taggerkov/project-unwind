using System;
using UnityEngine;

namespace Unwind.UI
{
    /// <summary>Resolves the elements a screen needs from its canvas by path, once, when the screen is built.</summary>
    internal static class Hierarchy
    {
        /// <summary>The object at <paramref name="path"/> under <paramref name="root"/>.</summary>
        /// <exception cref="InvalidOperationException">No object is at the path.</exception>
        public static GameObject Require(Transform root, string path)
        {
            var child = root.Find(path);
            return child ? child.gameObject : throw new InvalidOperationException($"'{root.name}' has no child '{path}'.");
        }

        /// <summary>The <typeparamref name="T"/> on the object at <paramref name="path"/> under <paramref name="root"/>.</summary>
        /// <exception cref="InvalidOperationException">No object is at the path, or it has no <typeparamref name="T"/>.</exception>
        public static T Require<T>(Transform root, string path) where T : Component =>
            Require(root, path).TryGetComponent(out T component)
                ? component
                : throw new InvalidOperationException($"'{root.name}/{path}' has no {typeof(T).Name}.");

        /// <summary>The <typeparamref name="T"/> on the object at <paramref name="path"/>, or null when either is absent.</summary>
        public static T Optional<T>(Transform root, string path) where T : Component
        {
            var child = root.Find(path);
            return child && child.TryGetComponent(out T component) ? component : null;
        }
    }
}
