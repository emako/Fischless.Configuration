namespace Fischless.Configuration;

/// <summary>
/// Defines a simple serializer abstraction used by the configuration manager
/// to read and write configuration objects to files. Implementations are
/// provided for JSON, YAML and INI formats in the project.
/// </summary>
public interface IConfigurationSerializer
{
    /// <summary>
    /// Serialize an object to a string representation.
    /// </summary>
    /// <typeparam name="T">Type of the object to serialize.</typeparam>
    /// <param name="obj">Object instance or null.</param>
    /// <returns>A textual representation of the object.</returns>
    public string SerializeObject<T>(T? obj);

    /// <summary>
    /// Deserialize a typed object from its string representation.
    /// </summary>
    /// <typeparam name="T">Target type to deserialize to.</typeparam>
    /// <param name="input">The input string to deserialize.</param>
    /// <returns>An instance of <typeparamref name="T"/> or null on failure.</returns>
    public T? DeserializeObject<T>(string input);

    /// <summary>
    /// Serialize an object and write it to a file.
    /// </summary>
    /// <typeparam name="T">Type of the object to serialize.</typeparam>
    /// <param name="fileName">Target file path.</param>
    /// <param name="obj">Object instance or null.</param>
    /// <returns>True if the write succeeded, false otherwise.</returns>
    public bool SerializeFile<T>(string fileName, T? obj);

    /// <summary>
    /// Read a file and deserialize it into the requested type.
    /// </summary>
    /// <typeparam name="T">Target type to deserialize to.</typeparam>
    /// <param name="fileName">Source file path.</param>
    /// <returns>An instance of <typeparamref name="T"/> or null on error.</returns>
    public T? DeserializeFile<T>(string fileName);
}
