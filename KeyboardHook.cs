using System.Runtime.InteropServices;

namespace Jnob;

public enum KnobEvent { RotateUp, RotateDown, PressDown, PressUp }

/// <summary>
/// Global low-level keyboard hook. It intercepts the three virtual keys the knob emits,
/// swallows them (so they never reach the system's Master volume), and raises <see cref="Knob"/>.
/// The callback runs on the thread that called <see cref="Install"/> — here, the WPF UI thread —
/// so handlers may touch UI directly.
/// </summary>
public sealed class KeyboardHook : IDisposable
{
    private readonly Native.LowLevelKeyboardProc _proc;
    private IntPtr _hook = IntPtr.Zero;
    private bool _pressIsDown;

    public int VkUp { get; init; } = Native.VK_VOLUME_UP;
    public int VkDown { get; init; } = Native.VK_VOLUME_DOWN;
    public int VkPress { get; init; } = Native.VK_VOLUME_MUTE;

    public event Action<KnobEvent>? Knob;

    public KeyboardHook()
    {
        _proc = HookCallback; // keep the delegate alive for the lifetime of the hook
    }

    public void Install()
    {
        _hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _proc, Native.GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException("SetWindowsHookEx failed, error " + Marshal.GetLastWin32Error());
        Log.Write($"Hook installed (up=0x{VkUp:X2} down=0x{VkDown:X2} press=0x{VkPress:X2})");
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = (int)wParam;
            var data = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
            int vk = (int)data.vkCode;
            bool isDown = msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN;
            bool isUp = msg == Native.WM_KEYUP || msg == Native.WM_SYSKEYUP;

            if (vk == VkUp || vk == VkDown || vk == VkPress)
            {
                try
                {
                    if (vk == VkUp && isDown) Knob?.Invoke(KnobEvent.RotateUp);
                    else if (vk == VkDown && isDown) Knob?.Invoke(KnobEvent.RotateDown);
                    else if (vk == VkPress && isDown && !_pressIsDown) { _pressIsDown = true; Knob?.Invoke(KnobEvent.PressDown); }
                    else if (vk == VkPress && isUp) { _pressIsDown = false; Knob?.Invoke(KnobEvent.PressUp); }
                }
                catch (Exception ex) { Log.Write("HookCallback: " + ex.Message); }

                return (IntPtr)1; // swallow: do not pass the knob's keys to the rest of the system
            }
        }
        return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            Native.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
            Log.Write("Hook removed");
        }
    }
}
