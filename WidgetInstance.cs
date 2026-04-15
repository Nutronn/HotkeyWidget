using WigiDashWidgetFramework.WidgetUtility;
using PictureWidget;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using HandyControl.Tools.Extension;
using WigiDashWidgetFramework;

namespace HotkeyWidget {
    public partial class HotkeyWidgetInstance : PictureWidgetInstance
    {

        public HotkeyWidgetInstance(HotkeyWidgetServer parent, WidgetSize widgetSize, Guid instanceGuid, string resourcePath) : base(parent, widgetSize, instanceGuid, resourcePath)
        {
            
        }

        public ObservableCollection<Guid> Actions = new ObservableCollection<Guid>();
        public ObservableCollection<Guid> ActionsToggled = new ObservableCollection<Guid>();

        private bool _isToggled = false;

        public Image HotkeyImage = null;
        public Image HotkeyImageToggled = null;

        public string HotkeyImagePath = "";
        public string HotkeyImageToggledPath = "";
        public bool SendTextEnabled = false;
        public string SendTextValue = string.Empty;
        public bool SendTextPressEnter = true;

        public override void ClickEvent(ClickType click_type, int x, int y) {
            if(click_type == ClickType.Single) {

                if(_isToggled && ActionsToggled.Count != 0)
                {
                    foreach (Guid guid in ActionsToggled)
                    {
                        WidgetObject.WidgetManager.TriggerAction(guid);
                    }
                } else
                {
                    foreach (Guid guid in Actions)
                    {
                        WidgetObject.WidgetManager.TriggerAction(guid);
                    }
                }

                ExecuteConfiguredTextInput();

                if(_isToggled && HotkeyImage != null)
                {

                    ImagePath = HotkeyImagePath;
                    CachedImagePath = HotkeyImagePath;
                    CachedImage = HotkeyImage;

                    _isToggled = false;

                } 
                else
                {
                    if (HotkeyImageToggled != null)
                    {
                        ImagePath = HotkeyImageToggledPath;
                        CachedImagePath = HotkeyImageToggledPath;
                        CachedImage = HotkeyImageToggled;

                        _isToggled = true;
                    }
                }

                DrawFrame();
            }

        }

        public void RemoveImage(bool isToggled)
        {
            if (isToggled)
            {
                HotkeyImageToggled = null;
                HotkeyImageToggledPath = null;

                UpdateImageCache();

                ImagePath = HotkeyImagePath;
                CachedImagePath = HotkeyImagePath;
                CachedImage = HotkeyImage;

                _isToggled = false;
            }
            else
            {
                HotkeyImage = null;
                HotkeyImagePath = null;
                
                UpdateImageCache();

                ImagePath = HotkeyImageToggledPath;
                CachedImagePath = HotkeyImageToggledPath;
                CachedImage = HotkeyImage;

                _isToggled = true;
            }

            DrawFrame();
        }

        public override void SaveSettings()
        {
            base.SaveSettings();

            // Unbind actions to fix the order
            foreach (Guid actionGuid in Actions)
            {
                base.WidgetObject.WidgetManager.UnbindAction(this, actionGuid);
            }
            foreach (Guid actionGuid in ActionsToggled)
            {
                base.WidgetObject.WidgetManager.UnbindAction(this, actionGuid, 1);
            }

            // Rebind actions
            foreach (Guid actionGuid in Actions)
            {
                base.WidgetObject.WidgetManager.BindAction(this, actionGuid);
            }
            foreach (Guid actionGuid in ActionsToggled)
            {
                base.WidgetObject.WidgetManager.BindAction(this, actionGuid, 1);
            }

            base.WidgetObject.WidgetManager.StoreSetting(this, nameof(SendTextEnabled), SendTextEnabled.ToString());
            base.WidgetObject.WidgetManager.StoreSetting(this, nameof(SendTextValue), SendTextValue ?? string.Empty);
            base.WidgetObject.WidgetManager.StoreSetting(this, nameof(SendTextPressEnter), SendTextPressEnter.ToString());

        }

        public override void UpdateSettings()
        {
            UpdateImageCache();

            base.UpdateSettings();
        }

        public void UpdateImageCache()
        {
            if (!string.IsNullOrEmpty(HotkeyImagePath))
            {
                if (Path.GetExtension(HotkeyImagePath) == ".svg")
                {
                    CachedVectorArgs = (VectorColor, VectorScale);
                    HotkeyImage = GetBitmapFromSvg(HotkeyImagePath);
                }
                else
                {
                    try
                    {
                        byte[] imageBytes = File.ReadAllBytes(HotkeyImagePath);
                        HotkeyImage = Image.FromStream(new MemoryStream(imageBytes));
                    }
                    catch (Exception e)
                    {
                        //Logger.Error(e, $"Failed to load image from {HotkeyImagePath}");
                    }
                }
            }
            else
            {
                HotkeyImage = null;
            }

            if (!string.IsNullOrEmpty(HotkeyImageToggledPath))
            {
                if (Path.GetExtension(HotkeyImageToggledPath) == ".svg")
                {
                    CachedVectorArgs = (VectorColor, VectorScale);
                    HotkeyImageToggled = GetBitmapFromSvg(HotkeyImageToggledPath);
                }
                else
                {
                    try
                    {
                        byte[] imageBytes = File.ReadAllBytes(HotkeyImageToggledPath);
                        HotkeyImageToggled = Image.FromStream(new MemoryStream(imageBytes));
                    }
                    catch (Exception e)
                    {
                        //Logger.Error(e, $"Failed to load image from {HotkeyImageToggledPath}");
                    }
                }
            }
            else
            {
                HotkeyImageToggled = null;
            }

            CachedImage = null;
        }

        private void ExecuteConfiguredTextInput()
        {
            if (!SendTextEnabled)
            {
                return;
            }

            if (string.IsNullOrEmpty(SendTextValue) && !SendTextPressEnter)
            {
                return;
            }

            try
            {
                SendUnicodeText(SendTextValue ?? string.Empty);

                if (SendTextPressEnter)
                {
                    SendVirtualKey(VK_RETURN);
                }
            }
            catch (Exception exception)
            {
                WidgetObject.WidgetManager.WriteLogMessage(
                    this,
                    LogLevel.ERROR,
                    "Failed to send configured text input.",
                    exception.ToString());
            }
        }

        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;
        private const ushort VK_RETURN = 0x0D;

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        private static void SendUnicodeText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            var inputs = new List<INPUT>(text.Length * 2);
            foreach (char character in text)
            {
                inputs.Add(CreateUnicodeInput(character, keyUp: false));
                inputs.Add(CreateUnicodeInput(character, keyUp: true));
            }

            SendInputBatch(inputs);
        }

        private static void SendVirtualKey(ushort virtualKey)
        {
            var inputs = new[]
            {
                CreateVirtualKeyInput(virtualKey, keyUp: false),
                CreateVirtualKeyInput(virtualKey, keyUp: true)
            };

            SendInputBatch(inputs);
        }

        private static INPUT CreateUnicodeInput(char character, bool keyUp)
        {
            return new INPUT
            {
                type = INPUT_KEYBOARD,
                U = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = 0,
                        wScan = character,
                        dwFlags = KEYEVENTF_UNICODE | (keyUp ? KEYEVENTF_KEYUP : 0),
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };
        }

        private static INPUT CreateVirtualKeyInput(ushort virtualKey, bool keyUp)
        {
            return new INPUT
            {
                type = INPUT_KEYBOARD,
                U = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = virtualKey,
                        wScan = 0,
                        dwFlags = keyUp ? KEYEVENTF_KEYUP : 0,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };
        }

        private static void SendInputBatch(IReadOnlyList<INPUT> inputs)
        {
            if (inputs == null || inputs.Count == 0)
            {
                return;
            }

            var inputArray = new INPUT[inputs.Count];
            for (int i = 0; i < inputs.Count; i++)
            {
                inputArray[i] = inputs[i];
            }

            uint sentEvents = SendInput((uint)inputArray.Length, inputArray, Marshal.SizeOf(typeof(INPUT)));
            if (sentEvents != (uint)inputArray.Length)
            {
                throw new InvalidOperationException(
                    $"SendInput sent {sentEvents} of {inputArray.Length} keyboard events. Win32 error: {Marshal.GetLastWin32Error()}");
            }
        }

        public override void LoadSettings()
        {
            Actions.AddRange(WidgetObject.WidgetManager.GetBoundActions(this));
            ActionsToggled.AddRange(WidgetObject.WidgetManager.GetBoundActions(this, 1));

            if (WidgetObject.WidgetManager.LoadFile(this, "Image", out string imagePath))
            {
                HotkeyImagePath = imagePath;
            }

            if (WidgetObject.WidgetManager.LoadFile(this, "ImageToggle", out string imageTogglePath))
            {
                HotkeyImageToggledPath = imageTogglePath;
            }

            if (WidgetObject.WidgetManager.LoadSetting(this, nameof(SendTextEnabled), out string sendTextEnabled))
            {
                bool.TryParse(sendTextEnabled, out SendTextEnabled);
            }

            if (WidgetObject.WidgetManager.LoadSetting(this, nameof(SendTextValue), out string sendTextValue))
            {
                SendTextValue = sendTextValue ?? string.Empty;
            }

            if (WidgetObject.WidgetManager.LoadSetting(this, nameof(SendTextPressEnter), out string sendTextPressEnter))
            {
                if (bool.TryParse(sendTextPressEnter, out bool pressEnter))
                {
                    SendTextPressEnter = pressEnter;
                }
            }

            UpdateImageCache();

            base.LoadSettings();
        }

    }
}

