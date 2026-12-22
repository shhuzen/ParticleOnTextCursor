using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Forms;

namespace ParticleOnTextCursor
{
    public static class CaretLocator
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct GUITHREADINFO
        {
            public uint cbSize;
            public uint flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT rcCaret;
        }

        [DllImport("user32.dll")]
        private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref System.Drawing.Point lpPoint);

        public static bool TryGetCaretScreenPoint(bool fallbackToMouse, out System.Drawing.Point result)
        {
            // 1. Fast Win32 GetGUIThreadInfo (Notepad, Word, WinForms, classic Win32 apps)
            GUITHREADINFO info = new GUITHREADINFO();
            info.cbSize = (uint)Marshal.SizeOf(info);
            if (GetGUIThreadInfo(0, ref info) && info.hwndCaret != IntPtr.Zero)
            {
                int caretX = info.rcCaret.Left;
                int caretY = info.rcCaret.Top + Math.Max(0, (info.rcCaret.Bottom - info.rcCaret.Top) / 2);
                System.Drawing.Point pt = new System.Drawing.Point(caretX, caretY);
                if (ClientToScreen(info.hwndCaret, ref pt))
                {
                    if (pt.X != 0 || pt.Y != 0)
                    {
                        result = pt;
                        return true;
                    }
                }
            }

            // 2. UI Automation TextPattern (WPF, Chromium/Edge/Chrome, VS Code, Electron where exposed)
            if (TryGetUiaCaretPoint(out result))
            {
                return true;
            }

            // 3. Optional fallback to mouse cursor position
            if (fallbackToMouse)
            {
                result = Cursor.Position;
                return true;
            }

            result = System.Drawing.Point.Empty;
            return false;
        }

        private static bool TryGetUiaCaretPoint(out System.Drawing.Point result)
        {
            result = System.Drawing.Point.Empty;
            try
            {
                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused == null) return false;

                object patternObj;
                if (focused.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
                {
                    TextPattern textPattern = patternObj as TextPattern;
                    if (textPattern != null)
                    {
                        TextPatternRange[] selection = textPattern.GetSelection();
                        if (selection != null && selection.Length > 0)
                        {
                            Rect[] rects = selection[0].GetBoundingRectangles();
                            if (rects != null && rects.Length > 0)
                            {
                                Rect r = rects[0];
                                if (!r.IsEmpty && !double.IsInfinity(r.Left) && !double.IsInfinity(r.Top))
                                {
                                    result = new System.Drawing.Point((int)r.Left, (int)(r.Top + r.Height / 2.0));
                                    return true;
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            return false;
        }
    }
}
