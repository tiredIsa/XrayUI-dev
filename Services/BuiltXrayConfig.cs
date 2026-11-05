namespace XrayUI.Services
{
    /// <summary>
    /// A built config plus the runtime facts the C# side needs from it.
    /// </summary>
    /// <param name="Json">The config text handed to xray.exe.</param>
    /// <param name="SystemProxyPort">The port SystemProxyService should advertise, read back out
    /// of the built config so a profile that moves the port cannot desync the two. Null when the
    /// config exposes no socks/http inbound on a plain integer port.</param>
    /// <param name="RouteTest">Where the running core answers route tests. Null only when a config
    /// profile declares its own api section.</param>
    public readonly record struct BuiltXrayConfig(string Json, int? SystemProxyPort, RouteTestEndpoint? RouteTest);
}
