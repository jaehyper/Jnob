using System.Windows.Threading;

namespace Jnob;

/// <summary>
/// Turns raw knob events into actions:
///   - turn        -> change the current target's volume
///   - tap (press)  -> switch to the NEXT target (Master -> app1 -> app2 -> ... -> wrap)
///   - idle a few seconds -> quietly reset back to Master, so the next tap starts from Master again
/// Pressing no longer mutes. Everything runs on the UI thread (the hook delivers events there).
/// </summary>
public sealed class KnobController
{
    private readonly AudioController _audio;
    private readonly Osd _osd;
    private readonly Config _config;
    private readonly DispatcherTimer _idle;

    private List<AudioTarget> _list = new();
    private int _index;             // position in _list; 0 == Master
    private bool _listLive;         // is _list a fresh list for the current "burst" of taps?
    private AudioTarget _target;    // what the knob currently adjusts

    private float Step => (float)(_config.StepPercent / 100.0);

    public string CurrentKey => _target.Key;
    public string CurrentKind => _target.Kind.ToString();

    public KnobController(AudioController audio, Osd osd, Config config)
    {
        _audio = audio;
        _osd = osd;
        _config = config;

        _list = _audio.GetTargets();          // [0] is always Master
        _index = 0;
        _target = _list.Count > 0 ? _list[0] : MasterFallback();

        _idle = new DispatcherTimer();
        _idle.Tick += (_, _) => ResetToMaster();
        if (_config.ResetToMasterSeconds > 0)
            _idle.Interval = TimeSpan.FromSeconds(_config.ResetToMasterSeconds);
    }

    private static AudioTarget MasterFallback() => new()
    {
        Kind = TargetKind.Master,
        Key = "MASTER",
        DisplayName = Strings.MasterName
    };

    /// <summary>Re-show the current target's OSD (used to preview a theme/language change).</summary>
    public void Preview() => ShowTarget(null);

    private void KickIdle()
    {
        if (_config.ResetToMasterSeconds <= 0) return;
        _idle.Stop();
        _idle.Start();
    }

    private void ResetToMaster()
    {
        _idle.Stop();
        _listLive = false;
        _index = 0;
        _list = _audio.GetTargets();
        _target = _list.Count > 0 ? _list[0] : MasterFallback();
        // silent on purpose: no OSD pop on auto-reset
    }

    /// <summary>Tray menu jumps straight to a target and makes it stick until the knob is used again.</summary>
    public void SetTarget(AudioTarget t)
    {
        _list = _audio.GetTargets();
        _index = _list.FindIndex(x => x.Kind == t.Kind && x.Key == t.Key);
        if (_index < 0) { _list.Insert(0, t); _index = 0; }
        _listLive = true;
        _target = _list[_index];
        _idle.Stop(); // an explicit choice should not time out on its own
        ShowTarget(null);
    }

    public void OnKnob(KnobEvent e)
    {
        try
        {
            switch (e)
            {
                case KnobEvent.PressDown: NextTarget(); break;   // a tap switches program
                case KnobEvent.RotateUp: AdjustVolume(+Step); break;
                case KnobEvent.RotateDown: AdjustVolume(-Step); break;
                case KnobEvent.PressUp: break;                    // ignored: press never mutes
            }
        }
        catch (Exception ex) { Log.Write("OnKnob: " + ex.Message); }
    }

    private void NextTarget()
    {
        if (!_listLive)
        {
            _list = _audio.GetTargets(); // refresh the app list when a new burst of taps begins
            _index = 0;                  // start from Master
            _listLive = true;
        }
        if (_list.Count == 0) return;

        _index = (_index + 1) % _list.Count;
        _target = _list[_index];
        ShowTarget($"{_index + 1}/{_list.Count}  ·  {Strings.TapToSwitch}");
        KickIdle();
    }

    private void AdjustVolume(float delta)
    {
        if (!_audio.TryGetState(_target, out float vol, out _))
        {
            _osd.ShowMessage(_target.DisplayName, _target.Icon, Strings.NotPlaying);
            KickIdle();
            return;
        }
        float nv = Math.Clamp(vol + delta, 0f, 1f);
        _audio.SetVolume(_target, nv);
        _osd.ShowVolume(_target.DisplayName, _target.Icon, nv, false, null);
        KickIdle();
    }

    private void ShowTarget(string? header)
    {
        if (_audio.TryGetState(_target, out float vol, out bool mute))
            _osd.ShowVolume(_target.DisplayName, _target.Icon, vol, mute, header);
        else
            _osd.ShowMessage(_target.DisplayName, _target.Icon, Strings.NotPlaying);
    }
}
