using System;
using UnityEditor;

/// <summary>
/// "MCP for Unity" sendet standardmäßig anonyme Nutzungsdaten. Diese Variable schaltet das ab,
/// nur für diesen Editor-Prozess und den daraus gestarteten MCP-Server.
/// Zum Wiedereinschalten diese Datei löschen und Unity neu starten.
/// </summary>
[InitializeOnLoad]
internal static class McpTelemetryOptOut
{
    static McpTelemetryOptOut()
    {
        Environment.SetEnvironmentVariable("DISABLE_TELEMETRY", "true");
    }
}
