namespace Source191.Cader.Ports;

/// <summary>A file's length and last write time (UTC): what changes when a program's executable is replaced, read without opening it.</summary>
public sealed record FileStamp(long Length, DateTimeOffset LastWrite);
