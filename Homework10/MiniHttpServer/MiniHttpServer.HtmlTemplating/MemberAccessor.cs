using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;

namespace MiniHttpServer.HtmlTemplating;

/// <summary>
/// Получает значения свойств модели через Reflection.
/// Поддерживает обычные объекты, анонимные типы и словари со строковыми ключами.
/// Найденные PropertyInfo кэшируются, поэтому повторные обращения дёшевы.
/// </summary>
internal static class MemberAccessor
{
    private static readonly ConcurrentDictionary<(Type Type, string Name), PropertyInfo?> PropertyCache = new();

    public static bool TryGetMember(object target, string name, out object? value)
    {
        if (target is IDictionary<string, object?> genericDictionary)
        {
            return genericDictionary.TryGetValue(name, out value);
        }

        if (target is IDictionary legacyDictionary)
        {
            if (legacyDictionary.Contains(name))
            {
                value = legacyDictionary[name];
                return true;
            }

            value = null;
            return false;
        }

        PropertyInfo? property = PropertyCache.GetOrAdd((target.GetType(), name), static key => FindProperty(key.Type, key.Name));
        if (property == null)
        {
            value = null;
            return false;
        }

        value = property.GetValue(target);
        return true;
    }

    private static PropertyInfo? FindProperty(Type type, string name)
    {
        return type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(p => p.Name == name && p.CanRead && p.GetIndexParameters().Length == 0);
    }
}
