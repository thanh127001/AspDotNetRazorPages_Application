using System.Collections;

namespace Application.Models;

public class AppLocalizedResource
    : IEnumerable<KeyValuePair<string, AppLocalizedResource>>
{
    private readonly Dictionary<string, AppLocalizedResource> _children
        = new(StringComparer.OrdinalIgnoreCase);

    public string Code { get; }

    public string? Value { get; set; }

    public bool IsGroup => _children.Count > 0;

    public bool HasValue => Value != null;

    public bool ResourceNotFound => !HasValue && !IsGroup;

    public int Count => _children.Count;

    public IReadOnlyDictionary<string, AppLocalizedResource>
        Children => _children;

    public AppLocalizedResource(string code)
    {
        Code = code;
    }

    public AppLocalizedResource this[string name]
    {
        get
        {
            var current = this;

            foreach (var part in name.Split('.'))
            {
                if (!current._children.TryGetValue(part, out var child))
                {
                    return new AppLocalizedResource(
                        string.IsNullOrEmpty(Code)
                            ? name
                            : $"{Code}.{name}");
                }

                current = child;
            }

            return current;
        }
    }

    public void Add(string code, string value)
    {
        var current = this;

        foreach (var part in code.Split('.'))
        {
            if (!current._children.TryGetValue(part, out var child))
            {
                var childCode = string.IsNullOrEmpty(current.Code)
                    ? part
                    : $"{current.Code}.{part}";

                child = new AppLocalizedResource(childCode);

                current._children.Add(part, child);
            }

            current = child;
        }

        current.Value = value;
    }

    public override string ToString()
    {
        return Value ?? Code;
    }

    public static implicit operator string(
        AppLocalizedResource resource)
    {
        return resource.ToString();
    }

    public IEnumerator<KeyValuePair<string, AppLocalizedResource>>
        GetEnumerator()
    {
        return _children.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public AppLocalizedResource Get(string code)
    {
        return this[code];
    }
}