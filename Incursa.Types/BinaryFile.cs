// Copyright (c) Samuel McAravey
// Licensed under the Apache License, Version 2.0.

namespace Incursa;

using System.IO;
using System.Text.Json.Serialization;

/// <summary>An immutable file value backed by an owned byte array.</summary>
public sealed record BinaryFile : IFile
{
    private readonly byte[] content;

    public BinaryFile(byte[] bytes, string fileName, string contentType)
    {
        CompatGuard.ThrowIfNull(bytes);
        this.content = (byte[])bytes.Clone();
        this.FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
        this.ContentType = contentType ?? throw new ArgumentNullException(nameof(contentType));
    }

    [JsonConstructor]
    public BinaryFile(string base64Data, string fileName, string contentType)
        : this(Convert.FromBase64String(base64Data), fileName, contentType) { }

    public BinaryFile(ReadOnlySpan<byte> bytes, string fileName, string contentType)
        : this(bytes.ToArray(), fileName, contentType) { }

    public BinaryFile(Stream stream, string fileName, string contentType)
        : this(ReadAllBytes(stream), fileName, contentType) { }

    public string FileName { get; }
    public string ContentType { get; }

    [JsonIgnore]
    public ReadOnlyMemory<byte> Content => this.content;

    public string Base64Data => Convert.ToBase64String(this.content);
    public byte[] ToArray() => (byte[])this.content.Clone();
    public Stream OpenRead() => new MemoryStream(this.content, writable: false);

    public static BinaryFile FromBase64(string base64, string fileName, string contentType) => new(Convert.FromBase64String(base64), fileName, contentType);
    public static BinaryFile FromBase64(string base64, string fileName) => new(Convert.FromBase64String(base64), fileName, "application/octet-stream");
    public static BinaryFile FromBase64(string base64) => new(Convert.FromBase64String(base64), "file", "application/octet-stream");

    public static BinaryFile FromPath(string path)
    {
        CompatGuard.ThrowIfNullOrWhiteSpace(path);
        string fileName = Path.GetFileName(path);
        return new BinaryFile(File.ReadAllBytes(path), fileName, MediaTypeFor(fileName));
    }

    public static BinaryFile FromFileInfo(FileInfo fileInfo)
    {
        CompatGuard.ThrowIfNull(fileInfo);
        return new BinaryFile(File.ReadAllBytes(fileInfo.FullName), fileInfo.Name, MediaTypeFor(fileInfo.Name));
    }

    private static byte[] ReadAllBytes(Stream stream)
    {
        CompatGuard.ThrowIfNull(stream);
        using var output = new MemoryStream();
        stream.CopyTo(output);
        return output.ToArray();
    }

    private static string MediaTypeFor(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".txt" => "text/plain",
        ".html" or ".htm" => "text/html",
        ".json" => "application/json",
        ".xml" => "application/xml",
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".svg" => "image/svg+xml",
        ".zip" => "application/zip",
        ".csv" => "text/csv",
        _ => "application/octet-stream",
    };
}
