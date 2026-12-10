using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class LanguageSelector : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown dropdown;

    private IEnumerator Start()
    {
        yield return LocalizationSettings.InitializationOperation;

        var locales = LocalizationSettings.AvailableLocales.Locales;
        var options = new List<string>();
        int current = 0;

        for (int i = 0; i < locales.Count; i++)
        {
            options.Add(locales[i].LocaleName);
            if (locales[i] == LocalizationSettings.SelectedLocale)
                current = i;
        }

        dropdown.ClearOptions();
        dropdown.AddOptions(options);
        dropdown.SetValueWithoutNotify(current);
        dropdown.onValueChanged.AddListener(OnLanguageChanged);

        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
    }

    private void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    private void OnLanguageChanged(int index)
    {
        LocalizationSettings.SelectedLocale =
            LocalizationSettings.AvailableLocales.Locales[index];
    }

    // Mantiene sincronizados los dos desplegables (menú y partida)
    private void OnLocaleChanged(Locale locale)
    {
        int i = LocalizationSettings.AvailableLocales.Locales.IndexOf(locale);
        if (i >= 0) dropdown.SetValueWithoutNotify(i);
    }
}