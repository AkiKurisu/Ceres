using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
namespace Ceres.Serialization.Editor
{
    [CustomPropertyDrawer(typeof(SerializedTypeBase), true)]
    public class SerializedTypeDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var reference = property.FindPropertyRelative("serializedTypeString");
            var fieldType = fieldInfo.FieldType;
            if (fieldType.IsArray)
            {
                fieldType = fieldType.GetElementType();
            }
            label = EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            var buttonRect = SerializedTypeGUI.PrefixLabel(position, property, label);
            if (SerializedTypeGUI.TypeButton(buttonRect, reference.stringValue))
            {
                SerializedTypeGUI.OpenTypeSearch(ReflectionUtility.GetGenericArgumentType(fieldType), selectType =>
                {
                    reference.stringValue = SerializedType.ToString(selectType);
                    property.serializedObject.ApplyModifiedProperties();
                });
            }
            EditorGUI.EndProperty();
        }
    }

    /// <summary>
    /// Shared layout of a serialized type selector: standard prefix label, short type name, full name in the tooltip
    /// </summary>
    public static class SerializedTypeGUI
    {
        private static GUIStyle _missingStyle;

        /// <summary>
        /// Draw the prefix label and return the control rect; array elements get no label
        /// </summary>
        public static Rect PrefixLabel(Rect position, SerializedProperty property, GUIContent label)
        {
            // Unity labels an array element with its first string field, which is the raw type string here
            if (property.propertyPath.EndsWith("]"))
            {
                label = GUIContent.none;
            }
            return EditorGUI.PrefixLabel(position, label);
        }

        /// <summary>
        /// Draw a dropdown button for a serialized type string, returning true when clicked
        /// </summary>
        public static bool TypeButton(Rect position, string serializedTypeString)
        {
            var content = GetContent(serializedTypeString, out bool missing);
            var style = EditorStyles.popup;
            if (missing)
            {
                _missingStyle ??= new GUIStyle(EditorStyles.popup)
                {
                    normal = { textColor = new Color(0.95f, 0.65f, 0.25f) },
                    focused = { textColor = new Color(0.95f, 0.65f, 0.25f) },
                    hover = { textColor = new Color(0.95f, 0.65f, 0.25f) }
                };
                style = _missingStyle;
            }
            return EditorGUI.DropdownButton(position, content, FocusType.Keyboard, style);
        }

        /// <summary>
        /// Draw a layout type selector with a standard prefix label, returning true when clicked
        /// </summary>
        public static bool LayoutTypeButton(GUIContent label, string serializedTypeString)
        {
            var position = EditorGUILayout.GetControlRect();
            position = EditorGUI.PrefixLabel(position, label);
            return TypeButton(position, serializedTypeString);
        }

        public static void OpenTypeSearch(Type searchType, Action<Type> onSelect)
        {
            var provider = ScriptableObject.CreateInstance<TypeSearchWindow>();
            provider.Initialize(searchType, onSelect);
            SearchWindow.Open(new SearchWindowContext(GUIUtility.GUIToScreenPoint(Event.current.mousePosition)), provider);
        }

        public static GUIContent GetContent(string serializedTypeString, out bool missing)
        {
            missing = false;
            // Earlier drawers stored "Null" for a cleared type
            if (string.IsNullOrEmpty(serializedTypeString) || serializedTypeString == "Null")
            {
                return new GUIContent("None");
            }
            Type type;
            try
            {
                type = SerializedType.FromString(serializedTypeString);
            }
            catch
            {
                type = null;
            }
            if (type != null)
            {
                return new GUIContent(type.Name, $"{type.FullName}\n{type.Assembly.GetName().Name}");
            }
            missing = true;
            var typeName = SerializedType.GetTypeName(serializedTypeString);
            if (string.IsNullOrEmpty(typeName)) typeName = serializedTypeString;
            var shortName = typeName.Split(',')[0];
            shortName = shortName[(shortName.LastIndexOf('.') + 1)..];
            return new GUIContent($"{shortName} (Missing)", $"Type '{typeName}' could not be found.");
        }
    }

    public class TypeSearchWindow : ScriptableObject, ISearchWindowProvider
    {
        private Texture2D _indentationIcon;
        
        private Action<Type> _typeSelectCallBack;
        
        private Type _searchType;
        
        public void Initialize(Type searchType, Action<Type> typeSelectCallBack)
        {
            _searchType = searchType;
            _typeSelectCallBack = typeSelectCallBack;
            _indentationIcon = new Texture2D(1, 1);
            _indentationIcon.SetPixel(0, 0, new Color(0, 0, 0, 0));
            _indentationIcon.Apply();
        }
        
        List<SearchTreeEntry> ISearchWindowProvider.CreateSearchTree(SearchWindowContext context)
        {
            var entries = new List<SearchTreeEntry>
            {
                new SearchTreeGroupEntry(new GUIContent("Select Type")),
                new(new GUIContent("<Null>", _indentationIcon)) { level = 1, userData = null }
            };
            List<Type> nodeTypes = FindSubClasses(_searchType).ToList();
            var groups = nodeTypes.GroupBy(t => t.Assembly);
            foreach (var group in groups)
            {
                entries.Add(new SearchTreeGroupEntry(new GUIContent($"Select {group.Key.GetName().Name}"), 1));
                var subGroups = group.GroupBy(x => x.Namespace);
                foreach (var subGroup in subGroups)
                {
                    // No namespace
                    if (string.IsNullOrEmpty(subGroup.Key))
                    {
                        foreach (var type in subGroup)
                        {
                            entries.Add(new SearchTreeEntry(new GUIContent(type.Name, _indentationIcon)) { level = 2, userData = type });
                        }
                        continue;
                    }
                    entries.Add(new SearchTreeGroupEntry(new GUIContent($"Select {subGroup.Key}"), 2));
                    foreach (var type in subGroup)
                    {
                        entries.Add(new SearchTreeEntry(new GUIContent(type.Name, _indentationIcon)) { level = 3, userData = type });
                    }
                }
            }
            return entries;
        }
        
        bool ISearchWindowProvider.OnSelectEntry(SearchTreeEntry searchTreeEntry, SearchWindowContext context)
        {
            var type = searchTreeEntry.userData as Type;
            _typeSelectCallBack?.Invoke(type);
            return true;
        }
        
        private static IEnumerable<Type> FindSubClasses(Type father)
        {
            return ReflectionUtility.GetLoadedAssemblies()
                            .SelectMany(a => a.GetTypes())
                            .Where(type => IsValidSerializedType(type) && father.IsAssignableFrom(type));
        }
        
        private static bool IsValidSerializedType(Type type)
        {
            if (type.IsAbstract) return false;
            if (!type.IsClass) return false;
            if (type.IsGenericType) return false;

            if (type.Name == "<>c")
            {
                return false;
            }
            return type.GetCustomAttribute<HideInSerializedTypeAttribute>() == null;
        }
    }
}