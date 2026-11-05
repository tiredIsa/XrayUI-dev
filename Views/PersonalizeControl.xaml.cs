using System;
using System.IO;
using Microsoft.UI.Xaml.Automation;
using Microsoft.Windows.Storage.Pickers;
using XrayUI.Helpers;
using XrayUI.Services;

namespace XrayUI.Views
{
    public sealed partial class PersonalizeControl
    {
        public PersonalizeViewModel ViewModel { get; set; } = null!;

        public string OnOffLabel(bool isOn) => isOn ? L.Dialog_On : L.Dialog_Off;

        public PersonalizeControl()
        {
            this.InitializeComponent();

            LocalizationBindings.Bind(AppLanguageExpander, "AutomationProperties.SetName", () => AutomationProperties.SetName(AppLanguageExpander, L.Personalize_LanguageRegionExpanderAutomationName));
            LocalizationBindings.Bind(ExportPresetButton, "AutomationProperties.SetName", () => AutomationProperties.SetName(ExportPresetButton, L.Personalize_ExportTooltip));
            LocalizationBindings.Bind(ImportDropDownButton, "AutomationProperties.SetName", () => AutomationProperties.SetName(ImportDropDownButton, L.Personalize_ImportTooltip));
            LocalizationBindings.Bind(ClearDataButton, "AutomationProperties.SetName", () => AutomationProperties.SetName(ClearDataButton, L.Personalize_ClearDataTooltip));
            LocalizationBindings.Bind(ClearDataButton, "ToolTipService.SetToolTip", () => ToolTipService.SetToolTip(ClearDataButton, L.Personalize_ClearDataTooltip));

            LocalizationBindings.Bind(ToggleHotkeyButton, "AutomationProperties.SetName", () => AutomationProperties.SetName(ToggleHotkeyButton, L.Personalize_HotkeyToggleAutomationName));
            LocalizationBindings.Bind(RestoreHotkeyButton, "AutomationProperties.SetName", () => AutomationProperties.SetName(RestoreHotkeyButton, L.Personalize_HotkeyRestoreAutomationName));
            LocalizationBindings.Bind(RoutingHotkeyButton, "AutomationProperties.SetName", () => AutomationProperties.SetName(RoutingHotkeyButton, L.Personalize_HotkeyRoutingAutomationName));
            LocalizationBindings.Bind(ToggleHotkeyButton, "ToolTipService.SetToolTip", () => ToolTipService.SetToolTip(ToggleHotkeyButton, L.Personalize_HotkeyRecordTooltip));
            LocalizationBindings.Bind(RestoreHotkeyButton, "ToolTipService.SetToolTip", () => ToolTipService.SetToolTip(RestoreHotkeyButton, L.Personalize_HotkeyRecordTooltip));
            LocalizationBindings.Bind(RoutingHotkeyButton, "ToolTipService.SetToolTip", () => ToolTipService.SetToolTip(RoutingHotkeyButton, L.Personalize_HotkeyRecordTooltip));
        }

        private async void ExportPresetButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var exportDir = await ViewModel.ExportPresetAsync();
                ShowInfo(InfoBarSeverity.Success,
                    XrayUI.Helpers.LocalizedText.Key("Personalize_ExportSuccess"),
                    XrayUI.Helpers.LocalizedText.Format("Personalize_ExportSuccessMsgFmt", exportDir));
            }
            catch (Exception ex)
            {
                ShowInfo(InfoBarSeverity.Error, XrayUI.Helpers.LocalizedText.Key("Error_ExportFailed"), ex.Message);
            }
        }

        private async void ImportPresetButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!PersonalizeViewModel.PresetExists())
                {
                    ShowInfo(InfoBarSeverity.Warning,
                        XrayUI.Helpers.LocalizedText.Key("Personalize_PresetMissingTitle"),
                        XrayUI.Helpers.LocalizedText.Key("Personalize_PresetMissingMsg"));
                    return;
                }

                if (ViewModel.IsProxyRunning?.Invoke() == true)
                {
                    ShowInfo(InfoBarSeverity.Warning,
                        XrayUI.Helpers.LocalizedText.Key("Personalize_ImportBlockedTitle"),
                        XrayUI.Helpers.LocalizedText.Key("Personalize_ImportBlockedMsg"));
                    return;
                }

                var result = await ViewModel.ConfirmAndImportPresetAsync();
                if (result is null) return;

                // Both extras share the format string's single trailing slot, so no new
                // placeholder is needed for the second one.
                LocalizedText advanced = (result.ImportedAdvancedRouting
                        ? LocalizedText.Key("Personalize_ImportAdvancedSuffix") : "")
                    + (result.ImportedProfiles > 0
                        ? LocalizedText.Key("Personalize_ImportProfilesSuffix") : "");
                ShowInfo(InfoBarSeverity.Success,
                    XrayUI.Helpers.LocalizedText.Key("Personalize_ImportSuccess"),
                    XrayUI.Helpers.LocalizedText.Format("Personalize_ImportSuccessMsg",
                        result.ImportedServers,
                        result.ImportedSubscriptions,
                        result.ImportedCustomRules,
                        advanced));
            }
            catch (Exception ex)
            {
                ShowInfo(InfoBarSeverity.Error, XrayUI.Helpers.LocalizedText.Key("Personalize_ImportFailed"), ex.Message);
            }
        }

        private async void ImportClashConfig_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ViewModel.IsProxyRunning?.Invoke() == true)
                {
                    ShowInfo(InfoBarSeverity.Warning,
                        XrayUI.Helpers.LocalizedText.Key("Personalize_ImportBlockedTitle"),
                        XrayUI.Helpers.LocalizedText.Key("Personalize_ImportBlockedMsg"));
                    return;
                }

                // Desktop picker (not Windows.Storage.Pickers): it returns a path and
                // also works when the process is elevated after a TUN session.
                var picker = new FileOpenPicker(ThemeHelper.MainWindow!.AppWindow.Id)
                {
                    SuggestedStartLocation = PickerLocationId.ComputerFolder,
                };
                picker.FileTypeFilter.Add(".yaml");
                picker.FileTypeFilter.Add(".yml");

                var file = await picker.PickSingleFileAsync();
                if (file is null) return;

                var text = await File.ReadAllTextAsync(file.Path);
                var (imported, skipped) = await ViewModel.ImportClashConfigAsync(text);

                if (imported == 0)
                {
                    ShowInfo(InfoBarSeverity.Warning,
                        XrayUI.Helpers.LocalizedText.Key("Personalize_ClashImportNoNodesTitle"),
                        XrayUI.Helpers.LocalizedText.Key("Personalize_ClashImportNoNodesMsg"));
                    return;
                }

                ShowInfo(InfoBarSeverity.Success,
                    XrayUI.Helpers.LocalizedText.Key("Personalize_ClashImportSuccess"),
                    XrayUI.Helpers.LocalizedText.Format("Personalize_ClashImportSuccessMsg", imported, skipped));
            }
            catch (Exception ex)
            {
                ShowInfo(InfoBarSeverity.Error, XrayUI.Helpers.LocalizedText.Key("Personalize_ClashImportFailed"), ex.Message);
            }
        }

        private async void ClearDataButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsEnabled) return;
            IsEnabled = false;
            try
            {
                var result = await ViewModel.ConfirmAndResetAllDataAsync();
                if (result == PersonalizeViewModel.ClearDataResult.BlockedByProxy)
                {
                    ShowInfo(InfoBarSeverity.Warning,
                        L.Personalize_ClearDataBlockedTitle,
                        L.Personalize_ClearDataBlockedMsg);
                    return;
                }
                if (result != PersonalizeViewModel.ClearDataResult.Cleared) return;

                App.Restart();
            }
            catch (Exception ex)
            {
                ShowInfo(InfoBarSeverity.Error, L.Personalize_ClearDataFailed, ex.Message);
            }
            finally
            {
                IsEnabled = true;
            }
        }

        private void ShowInfo(InfoBarSeverity severity, LocalizedText title, LocalizedText message)
        {
            OperationInfoBar.Severity = severity;
            LocalizationBindings.Bind(OperationInfoBar, "Title", () => OperationInfoBar.Title = title.Value);
            LocalizationBindings.Bind(OperationInfoBar, "Message", () => OperationInfoBar.Message = message.Value);
            OperationInfoBar.IsOpen = true;
        }

        private async void LanguageRestartButton_Click(object sender, RoutedEventArgs e)
        {
            // Restarting after a refused save would bring the app back on the old language and
            // region with no explanation. ApplyPendingChangesAsync has already said why.
            if (!await ViewModel.ApplyPendingChangesAsync()) return;
            App.Restart();
        }

        // ── Hotkeys ───────────────────────────────────────────────────────────
        // Capture happens in a dialog (HotkeyRecorderControl, shown via IDialogService) rather
        // than inline on the row — easier to discover than "click then press keys" for users
        // unfamiliar with the pattern. The dialog itself has no Win32 knowledge; the actual
        // RegisterHotKey probe happens here, after it closes, so a conflict can be reported and
        // the previous (unchanged) binding re-asserted without the dialog needing to know about it.

        private async void HotkeyButton_Click(object sender, RoutedEventArgs e)
        {
            var id = ReferenceEquals(sender, ToggleHotkeyButton) ? GlobalHotkeyStore.ToggleId
                : ReferenceEquals(sender, RestoreHotkeyButton) ? GlobalHotkeyStore.RestoreId
                : GlobalHotkeyStore.RoutingId;
            var (mods, vk) = GlobalHotkeyStore.GetCombo(id);
            var result = await ViewModel.Dialogs.ShowHotkeyRecorderDialogAsync(XrayUI.Helpers.LocalizedText.Key("Personalize_HotkeysDialogTitle"), mods, vk);
            if (result is null) return; // cancelled — nothing touched

            var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(ThemeHelper.MainWindow);

            if (result.Value.cleared)
            {
                HotkeyInterop.UnregisterHotKey(hWnd, id);
                ViewModel.ClearHotkey(id);
                ShowHotkeySaved(LocalizedText.Key("Personalize_HotkeyClearedMsg"));
                return;
            }

            HotkeyInterop.UnregisterHotKey(hWnd, id);
            if (!HotkeyInterop.RegisterHotKey(hWnd, id, result.Value.mods | GlobalHotkeyStore.ModNoRepeat, result.Value.vk))
            {
                await ViewModel.Dialogs.ShowErrorAsync(XrayUI.Helpers.LocalizedText.Key("Personalize_HotkeyConflictTitle"), XrayUI.Helpers.LocalizedText.Key("Personalize_HotkeyConflictMsg"));
                // Store wasn't mutated — re-assert whatever was previously registered for this id.
                GlobalHotkeyStore.NotifyHotkeysChanged();
                return;
            }

            ViewModel.SetHotkey(id, result.Value.mods, result.Value.vk);
            ShowHotkeySaved(LocalizedText.Key("Personalize_HotkeySavedMsg"));
        }

        // The hotkey is live the moment this fires (RegisterHotKey already succeeded above) —
        // independent of the page's "完成" button, which only persists it to disk for next
        // launch. This confirms that to the user instead of leaving the button's silent text
        // change as the only feedback.
        private void ShowHotkeySaved(LocalizedText message)
        {
            LocalizationBindings.Bind(HotkeySavedInfoBar, "Message", () => HotkeySavedInfoBar.Message = message.Value);
            HotkeySavedInfoBar.IsOpen = true;
        }
    }
}
