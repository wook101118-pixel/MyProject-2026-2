using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-10000)]
[DisallowMultipleComponent]
public sealed class InputBindingOverrideLoader : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;

    private void Awake()
    {
        if (inputActions == null) return;
        string json = PlayerPrefs.GetString(InputBindingSettingsController.PlayerPrefsKey, string.Empty);
        if (string.IsNullOrEmpty(json) == false)
        {
            inputActions.LoadBindingOverridesFromJson(json);
        }
    }
}
