namespace ADBCapture.Core.Automation;

/// <summary>
/// Variable storage for automation scripts.
/// Thread-safe string-based variable system.
/// </summary>
public sealed class VariableStore
{
    private readonly Dictionary<string, object> _variables = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();
    
    /// <summary>
    /// Sets a variable value.
    /// </summary>
    public void Set(string name, object value)
    {
        lock (_lock)
        {
            _variables[name] = value;
        }
    }
    
    /// <summary>
    /// Gets a variable value.
    /// </summary>
    public T? Get<T>(string name, T? defaultValue = default)
    {
        lock (_lock)
        {
            if (_variables.TryGetValue(name, out var value) && value is T typed)
                return typed;
            return defaultValue;
        }
    }
    
    /// <summary>
    /// Gets a string variable.
    /// </summary>
    public string GetString(string name, string defaultValue = "")
        => Get(name, defaultValue) ?? defaultValue;
    
    /// <summary>
    /// Gets an integer variable.
    /// </summary>
    public int GetInt(string name, int defaultValue = 0)
        => Get(name, defaultValue);
    
    /// <summary>
    /// Gets a double variable.
    /// </summary>
    public double GetDouble(string name, double defaultValue = 0.0)
        => Get(name, defaultValue);
    
    /// <summary>
    /// Checks if a variable exists.
    /// </summary>
    public bool Exists(string name)
    {
        lock (_lock)
        {
            return _variables.ContainsKey(name);
        }
    }
    
    /// <summary>
    /// Removes a variable.
    /// </summary>
    public bool Remove(string name)
    {
        lock (_lock)
        {
            return _variables.Remove(name);
        }
    }
    
    /// <summary>
    /// Clears all variables.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _variables.Clear();
        }
    }
    
    /// <summary>
    /// Gets all variable names.
    /// </summary>
    public string[] GetNames()
    {
        lock (_lock)
        {
            return [.. _variables.Keys];
        }
    }
    
    /// <summary>
    /// Replaces ${variable} placeholders in text.
    /// </summary>
    public string ExpandVariables(string text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains("${"))
            return text;
        
        lock (_lock)
        {
            foreach (var (name, value) in _variables)
            {
                text = text.Replace($"${{{name}}}", value?.ToString() ?? "", StringComparison.OrdinalIgnoreCase);
            }
        }
        
        return text;
    }
}
