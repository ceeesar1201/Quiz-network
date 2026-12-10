using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;

public static class Loc
{
    public const string UI = "UI_Texts";
    public const string Quiz = "Quiz_Texts";

    public static string Get(string table, string key, params object[] args)
    {
        return LocalizationSettings.StringDatabase.GetLocalizedString(
            table, key, null, FallbackBehavior.UseProjectSettings, args);
    }
}