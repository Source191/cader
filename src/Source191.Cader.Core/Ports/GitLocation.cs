namespace Source191.Cader.Ports;

/// <summary>Where a folder sits in git: the checkout's root and the main checkout it belongs to (the root itself for a main checkout), both as Windows paths.</summary>
public sealed record GitLocation(string Root, string MainCheckout);
