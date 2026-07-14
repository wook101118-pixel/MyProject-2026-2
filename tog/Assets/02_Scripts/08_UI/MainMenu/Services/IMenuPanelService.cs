using System;

public interface IMenuPanelService
{
    bool IsAnyPanelOpen { get; }
    event Action PanelOpened;
    event Action PanelClosed;
    void OpenSettings();
    void CloseCurrentPanel();
}
