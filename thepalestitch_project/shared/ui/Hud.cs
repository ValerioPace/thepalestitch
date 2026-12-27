using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;
using ThePaleStitch.Core;

namespace ThePaleStitch.UI;

/// <summary>
/// The play screen. Kept thin on purpose: one eye for light, one bar for noise,
/// one line for what to do. Everything else belongs to the world. The
/// breath is a sewn thread that thins and runs short, shown only while it is
/// not full (M2.7, CR-063). The health is a second thread above it, a seam
/// that tears at every wound (M2.14). The staff shows while he holds it (M2.20).
///
/// The hint line has two channels. A <b>context</b> hint explains the action in
/// progress and stays until replaced (the lock). A <b>notice</b> is temporary
/// (tutorial, bell); while it shows it covers the context hint, and when it
/// expires the context hint comes back.
///
/// Hint texts may name keys as placeholders, <c>{interact}</c> or <c>{move}</c>:
/// they are filled with the keys actually bound in the Input Map.
///
/// It knows no player and no guard (CR-010): what it shows arrives through
/// <see cref="GameEvents"/>, and the level drives the rest with the methods below.
/// </summary>
public partial class Hud : CanvasLayer
{
    private Label _objective;
    private Label _hint;
    private Label _prompt;
    private Label _stance;
    private Label _surface;
    private Label _alert;
    private Label _bell;
    private ProgressBar _noise;
    private ProgressBar _progress;
    private LightGem _gem;
    private Control _firstPerson;
    private Control _banner;
    private Label _bannerTitle;
    private Label _bannerBody;
    private StitchLine _breath;
    private float _breathWidth;
    private StitchLine _health;
    private Tween _tear;
    private Control _staff;

    private static readonly Regex KeyToken = new(@"\{(\w+)\}");

    private GameEvents.PlayerStatus? _status;
    private float _stamina;
    private float _staminaMax;
    private float _shownBreath = -1f;

    /// <summary>Thinnest the breath thread gets, as a share of its full width.</summary>
    private const float ThinnestThread = 0.3f;
    /// <summary>Seconds the health seam takes to tear down to what is left.</summary>
    private const float TearSeconds = 0.25f;
    private readonly Dictionary<ulong, float> _suspicion = new();
    private bool _alarm;
    private string _contextKey = "";
    private string _noticeKey = "";
    private float _noticeLeft;
    private Tween _hintTween;

    /// <summary>What the eye, the stance, the prompt and the alert show now (scenarios).</summary>
    public float EyeValue => (float)_gem.Value;
    public string StanceText => _stance.Text;
    public string PromptText => _prompt.Text;
    public string AlertText => _alert.Text;
    /// <summary>Whether the breath thread shows, and how much of it is left, 0..1 (scenarios).</summary>
    public bool BreathVisible => _breath.Visible;
    public float BreathShown => _breath.Progress;
    /// <summary>Whether the health seam shows, and how much of it still holds, 0..1 (scenarios).</summary>
    public bool HealthVisible => _health.Visible;
    public float HealthShown => _health.Progress;

    /// <summary>Whether the staff in hand shows (scenarios).</summary>
    public bool StaffVisible => _staff.Visible;

    /// <summary>
    /// The one hint of the staff has been given (M2.20): it comes the first time
    /// he takes one, and never again until the game is closed. The scenarios take it back.
    /// </summary>
    public static bool StaffHintGiven { get; set; }

    /// <summary>Seconds the hint of the staff stays.</summary>
    private const float StaffHintSeconds = 8f;

    /// <summary>Translation key of the hint currently shown, or empty. Used by the tests.</summary>
    public string VisibleHintKey => _noticeKey != "" ? _noticeKey : _contextKey;

    public override void _EnterTree()
    {
        GameEvents.PlayerChanged += OnPlayer;
        GameEvents.StaminaChanged += OnStamina;
        GameEvents.HealthChanged += OnHealth;
        GameEvents.StaffChanged += OnStaff;
        GameEvents.SuspicionChanged += OnSuspicion;
        GameEvents.AlarmRaised += OnAlarm;
        GameEvents.ActorLeft += OnActorLeft;
    }

    public override void _ExitTree()
    {
        GameEvents.PlayerChanged -= OnPlayer;
        GameEvents.StaminaChanged -= OnStamina;
        GameEvents.HealthChanged -= OnHealth;
        GameEvents.StaffChanged -= OnStaff;
        GameEvents.SuspicionChanged -= OnSuspicion;
        GameEvents.AlarmRaised -= OnAlarm;
        GameEvents.ActorLeft -= OnActorLeft;
    }

    private void OnPlayer(GameEvents.PlayerStatus status) => _status = status;
    private void OnStamina(float value, float max)
    {
        _stamina = value;
        _staminaMax = max;
    }

    /// <summary>A wound: the seam shows and tears, stitch by stitch, down to what is left.</summary>
    private void OnHealth(float value, float max)
    {
        if (_health == null || max <= 0f) return;
        _health.Visible = value < max;
        _tear?.Kill();
        _tear = CreateTween();
        _tear.TweenProperty(_health, "Progress", Mathf.Clamp(value / max, 0f, 1f), TearSeconds);
    }

    /// <summary>A staff in his hands, or no more. The keys are told once.</summary>
    private void OnStaff(bool held)
    {
        if (_staff == null) return;
        _staff.Visible = held;
        if (!held || StaffHintGiven) return;
        StaffHintGiven = true;
        Notify("HINT_STAFF", StaffHintSeconds);
    }

    private void OnSuspicion(Node actor, float value) => _suspicion[actor.GetInstanceId()] = value;
    private void OnAlarm(Node actor) => _alarm = true;
    private void OnActorLeft(Node actor) => _suspicion.Remove(actor.GetInstanceId());

    public override void _Ready()
    {
        _objective = GetNode<Label>("%Objective");
        _hint = GetNode<Label>("%Hint");
        _prompt = GetNode<Label>("%Prompt");
        _stance = GetNode<Label>("%Stance");
        _surface = GetNode<Label>("%Surface");
        _alert = GetNode<Label>("%Alert");
        _bell = GetNode<Label>("%Bell");
        _noise = GetNode<ProgressBar>("%Noise");
        _progress = GetNode<ProgressBar>("%ActionProgress");
        _gem = GetNode<LightGem>("%LightGem");
        _firstPerson = GetNode<Control>("%FirstPersonOverlay");
        _banner = GetNode<Control>("%Banner");
        _bannerTitle = GetNode<Label>("%BannerTitle");
        _bannerBody = GetNode<Label>("%BannerBody");
        _breath = GetNode<StitchLine>("%Breath");
        _breathWidth = _breath.ThreadWidth;
        _health = GetNode<StitchLine>("%Health");
        _staff = GetNode<Control>("%Staff");

        _hint.Text = "";
        _hint.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _hint.Modulate = new Color(1, 1, 1, 0);
        _prompt.Text = "";
        _alert.Text = "";
        _bell.Visible = false;
        _progress.Visible = false;
        _firstPerson.Visible = false;
        _banner.Visible = false;
        _breath.Visible = false;
        _health.Visible = false;
        _staff.Visible = false;
    }

    public override void _Process(double delta)
    {
        if (_status is not { } player) return;

        _gem.Value = player.Visibility;
        _noise.Value = player.Noise;
        _stance.Text = player.StanceKey;
        _surface.Text = player.SurfaceKey;

        _prompt.Text = player.PromptKey != ""
            ? $"[{KeyLabel(InputActions.Interact)}]  {Tr(player.PromptKey)}"
            : "";

        float worst = 0f;
        foreach (float value in _suspicion.Values) worst = Mathf.Max(worst, value);
        bool alarm = _alarm;
        _alert.Text = alarm ? "!" : worst > 0.25f ? "?" : "";
        _alert.Modulate = alarm
            ? new Color("b3261e")
            : new Color(0.85f, 0.82f, 0.75f, Mathf.Clamp(worst * 1.4f, 0.3f, 1f));

        UpdateBreath();

        if (_noticeLeft > 0f)
        {
            _noticeLeft -= (float)delta;
            if (_noticeLeft <= 0f)
            {
                _noticeKey = "";
                RefreshHint();
            }
        }
    }

    /// <summary>The breath thread: hidden when full, otherwise shorter and thinner as the breath goes.</summary>
    private void UpdateBreath()
    {
        bool show = _staminaMax > 0f && _stamina < _staminaMax;
        if (_breath.Visible != show) _breath.Visible = show;
        if (!show) return;
        float share = Mathf.Clamp(_stamina / _staminaMax, 0f, 1f);
        if (share == _shownBreath) return;
        _shownBreath = share;
        _breath.ThreadWidth = _breathWidth * Mathf.Lerp(ThinnestThread, 1f, share);
        _breath.Progress = share;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationTranslationChanged && _hint != null) RefreshHint(fade: false);
    }

    public void SetObjective(string key) => _objective.Text = key;

    /// <summary>Hint for the action in progress; stays until replaced. Empty clears it.</summary>
    public void SetContextHint(string key)
    {
        _contextKey = key ?? "";
        RefreshHint();
    }

    /// <summary>Temporary hint shown for <paramref name="seconds"/>, over the context hint.</summary>
    public void Notify(string key, float seconds)
    {
        _noticeKey = key ?? "";
        _noticeLeft = seconds;
        RefreshHint();
    }

    /// <summary>Takes a notice off before its time, if it is the one shown (M2.15: what it says is no longer true).</summary>
    public void Dismiss(string key)
    {
        if (_noticeKey == key) Notify("", 0f);
    }

    /// <summary>Progress of a first-person action, 0..1. Negative hides the bar.</summary>
    public void SetProgress(float value)
    {
        _progress.Visible = value >= 0f;
        _progress.Value = Mathf.Clamp(value, 0f, 1f);
    }

    public void SetFirstPerson(bool on) => _firstPerson.Visible = on;

    public void SetBell(bool tolling)
    {
        _bell.Visible = tolling;
        if (tolling) Notify("HINT_BELL", 6f);
    }

    public void ShowBanner(string titleKey, string bodyKey)
    {
        _contextKey = "";
        _noticeKey = "";
        RefreshHint();
        _bannerTitle.Text = titleKey;
        _bannerBody.Text = bodyKey;
        _banner.Modulate = new Color(1, 1, 1, 0);
        _banner.Visible = true;
        CreateTween().TweenProperty(_banner, "modulate:a", 1f, 1.2f);
    }

    private void RefreshHint(bool fade = true)
    {
        string key = VisibleHintKey;
        if (key != "") _hint.Text = FillKeys(Tr(key));
        float alpha = key == "" ? 0f : 1f;

        _hintTween?.Kill();
        if (!fade)
        {
            _hint.Modulate = new Color(1, 1, 1, alpha);
            return;
        }
        _hintTween = CreateTween();
        _hintTween.TweenProperty(_hint, "modulate:a", alpha, 0.4f);
    }

    /// <summary>Replace {action} placeholders with the bound keys. {move} stands for the four movement keys.</summary>
    public static string FillKeys(string text) =>
        KeyToken.Replace(text, match =>
        {
            string token = match.Groups[1].Value;
            if (token == "move")
                return KeyLabel(InputActions.MoveForward) + KeyLabel(InputActions.MoveLeft)
                     + KeyLabel(InputActions.MoveBack) + KeyLabel(InputActions.MoveRight);
            return InputMap.HasAction(token) ? KeyLabel(token) : match.Value;
        });

    /// <summary>The key bound to an action, as printed on the player's keyboard, or the button of the mouse.</summary>
    public static string KeyLabel(StringName action)
    {
        foreach (InputEvent e in InputMap.ActionGetEvents(action))
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left }) return TranslationServer.Translate("KEY_MOUSE_LEFT");
            if (e is not InputEventKey key) continue;
            // Without a display there is no keyboard layout to ask: use the physical key.
            bool layout = DisplayServer.GetName() != "headless";
            Key code = key.PhysicalKeycode != Key.None
                ? layout ? DisplayServer.KeyboardGetKeycodeFromPhysical(key.PhysicalKeycode) : key.PhysicalKeycode
                : key.Keycode;
            if (code == Key.None) code = key.PhysicalKeycode;
            return OS.GetKeycodeString(code);
        }
        return "?";
    }
}
