using UnityEditor;

namespace Unwind.Editor.Poses
{
    /// <summary>Edits a serialized <c>SerializedDictionary&lt;uint, T&gt;</c> through its backing list of key and value pairs.</summary>
    internal static class SerializedDictionaryProperty
    {
        private const string ListField = "_serializedList";
        private const string KeyField = "Key";
        private const string ValueField = "Value";

        /// <summary>The value property stored under <paramref name="key"/>, appending an entry when the key is absent.</summary>
        public static SerializedProperty FindOrAddValue(SerializedProperty dictionary, uint key)
        {
            var list = dictionary.FindPropertyRelative(ListField);
            for (var i = 0; i < list.arraySize; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative(KeyField).uintValue == key) return entry.FindPropertyRelative(ValueField);
            }
            var added = list.GetArrayElementAtIndex(list.arraySize++);
            added.FindPropertyRelative(KeyField).uintValue = key;
            return added.FindPropertyRelative(ValueField);
        }
    }
}
