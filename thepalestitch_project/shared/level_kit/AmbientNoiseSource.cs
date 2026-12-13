using System;
using Godot;
using ThePaleStitch.Senses;

namespace ThePaleStitch.LevelKit;

/// <summary>
/// A periodic ambient sound (the abbey bell) that masks footsteps while it
/// tolls, by driving <see cref="NoiseBus.AmbientMask"/>. Reusable: the level
/// only wires <see cref="RingingChanged"/> to whatever shows it.
///
/// Time advances in <c>_PhysicsProcess</c> (FIX-007): the mask changes only
/// between physics steps, never while footsteps or scrapes are being heard.
/// Give the source a lower <c>process_physics_priority</c> than the emitters it
/// masks, so they see the mask of the current step (Guide §23). Stop it with
/// <c>SetPhysicsProcess(false)</c>. The level still owns <see cref="NoiseBus.Reset"/>.
///
/// <see cref="Hammer"/> (M2.5, the trap) rings it without pause: from the next
/// physics step the cover swells as at the start of a toll and then holds at
/// full cover (<see cref="BellRules.HammerEnvelope"/>) until <see cref="StopHammer"/>.
/// The periodic tolling is untouched until then.
/// </summary>
[GlobalClass]
public partial class AmbientNoiseSource : Node
{
    /// <summary>Seconds between the starts of two tollings.</summary>
    [Export] public float Every = 32f;

    /// <summary>Seconds a toll lasts.</summary>
    [Export] public float Seconds = 7f;

    /// <summary>First toll after this fraction of <see cref="Every"/>.</summary>
    [Export(PropertyHint.Range, "0,1")] public float FirstAt = 0.5f;

    /// <summary>Envelope rise: the mask reaches full cover at 1 / Rise of the toll.</summary>
    [Export] public float Rise = 4f;

    /// <summary>Envelope fall: the mask dies away over the last 1 / Fall of the toll.</summary>
    [Export] public float Fall = 3f;

    private float _timer;
    private float _left;
    private bool _hammer;
    private float _hammerTime;
    private float _hammerFrom;

    /// <summary>Raised when a toll starts (true) or ends (false).</summary>
    public event Action<bool> RingingChanged;

    /// <summary>True while the sound is tolling, periodically or hammered.</summary>
    public bool Ringing => _hammer || _left > 0f;

    /// <summary>True while it is rung without pause (<see cref="Hammer"/>).</summary>
    public bool Hammering => _hammer;

    /// <summary>Seconds until the next toll starts (0 while it rings).</summary>
    public float SecondsToNext => Ringing ? 0f : Mathf.Max(0f, _timer);

    public override void _Ready()
    {
        _timer = Every * FirstAt;
        _left = 0f;
    }

    /// <summary>
    /// The mask is static: a source that leaves the tree while tolling clears
    /// it, so the next scene does not start masked even without a level script.
    /// </summary>
    public override void _ExitTree()
    {
        if (Ringing) NoiseBus.AmbientMask = 0f;
    }

    /// <summary>
    /// Rings without pause from the next physics step: the cover swells from
    /// where it is and holds at full cover. Raises <see cref="RingingChanged"/>
    /// (true) unless a toll is already sounding. A second call does nothing.
    /// </summary>
    public void Hammer()
    {
        if (_hammer) return;
        bool wasRinging = Ringing;
        _hammerFrom = _left > 0f ? BellRules.Envelope(1f - _left / Seconds, Rise, Fall) : 0f;
        _hammerTime = 0f;
        _hammer = true;
        _left = 0f;
        if (!wasRinging) RingingChanged?.Invoke(true);
    }

    /// <summary>Stops the hammering: silence at once, then the periodic tolling from a full <see cref="Every"/>.</summary>
    public void StopHammer()
    {
        if (!_hammer) return;
        _hammer = false;
        _timer = Every;
        NoiseBus.AmbientMask = 0f;
        RingingChanged?.Invoke(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_hammer)
        {
            _hammerTime += dt;
            NoiseBus.AmbientMask = BellRules.HammerEnvelope(_hammerFrom, _hammerTime, Seconds, Rise);
            return;
        }
        if (_left > 0f)
        {
            _left -= dt;
            // Swell in, hold, die away.
            float t = 1f - _left / Seconds;
            NoiseBus.AmbientMask = BellRules.Envelope(t, Rise, Fall);
            if (_left <= 0f)
            {
                NoiseBus.AmbientMask = 0f;
                RingingChanged?.Invoke(false);
            }
            return;
        }

        _timer -= dt;
        if (_timer > 0f) return;
        _timer = Every;
        _left = Seconds;
        RingingChanged?.Invoke(true);
    }
}
