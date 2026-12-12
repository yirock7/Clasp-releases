using AppleDeviceHub.Core.Resources;

namespace AppleDeviceHub.Core.Audio;

/// <summary>Two in-memory volume levels for the preview. No Windows audio or device access.</summary>
public sealed class DemoAudioOutputController(string headphones) : IAudioOutputController
{
    private bool _connected;
    private float _speakerVolume = 0.3f;
    private float _headphoneVolume = 0.45f;
    private string CurrentId => _connected ? "demo:headphones" : "demo:speakers";

    public event EventHandler? Changed;

    public void SetConnected(bool connected)
    {
        if (_connected == connected) return;
        _connected = connected;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public AudioOutputSnapshot Read() => new(
        [new AudioOutputEndpoint(CurrentId, _connected ? headphones : Strings.Demo_Speakers, true, null)],
        Enum.GetValues<AudioOutputRole>().ToDictionary(role => role, _ => (string?)CurrentId));

    public float? ReadVolume(string endpointId) => endpointId != CurrentId ? null
        : _connected ? _headphoneVolume : _speakerVolume;

    public AudioOutputWriteResult TrySetVolume(string endpointId, float scalar)
    {
        if (endpointId != CurrentId || !float.IsFinite(scalar) || scalar is < 0 or > 1)
            return new(false, Strings.AudioOutput_Volume_OutputChangedNotAdjusted);
        if (_connected) _headphoneVolume = scalar;
        else _speakerVolume = scalar;
        return new(true, "");
    }

    public AudioOutputWriteResult TryRestore(AudioOutputRestoreRequest request) => new(false, Strings.Settings_Audio_Unavailable_Demo);
    public AudioOutputWriteResult TrySetDefaultOutput(string endpointId) => new(false, Strings.Settings_Audio_Unavailable_Demo);
    public void Dispose() => Changed = null;
}
