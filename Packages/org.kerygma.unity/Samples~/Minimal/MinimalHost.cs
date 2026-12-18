using Kerygma;
using UnityEngine;

/// <summary>
/// The smallest complete host. Put it on a GameObject together with a Kerygma Host component,
/// enter play mode, and read it with: kerux watch org.example.game sample.seconds
/// </summary>
[RequireComponent(typeof(KerygmaHostBehaviour))]
public sealed class MinimalHost : MonoBehaviour
{
    private KerygmaHost _host;
    private KerygmaChannel _seconds, _frames, _tick;
    private int _whole;

    private void Awake()
    {
        _host = GetComponent<KerygmaHostBehaviour>().Host;
        _seconds = _host.DeclareState("sample.seconds", KerygmaFormat.Float32, "Seconds since the scene loaded");
        _frames = _host.DeclareState("sample.frames", KerygmaFormat.Int64, "Frames rendered");
        _tick = _host.DeclareEvent("sample.tick", KerygmaFormat.Utf8, "Sent once per whole second");
    }

    private void Update()
    {
        if (_host.Due(Time.unscaledDeltaTime))
        {
            _host.Publish(_seconds, Time.timeSinceLevelLoad);
            _host.Publish(_frames, (long)Time.frameCount);
        }
        int whole = (int)Time.timeSinceLevelLoad;
        if (whole != _whole)
        {
            _whole = whole;
            _host.EmitEvent(_tick, "second " + whole);
        }
    }
}
