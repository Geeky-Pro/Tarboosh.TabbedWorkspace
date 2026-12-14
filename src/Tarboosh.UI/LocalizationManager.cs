using System;
using System.Collections.Generic;
using System.Windows;

namespace Tarboosh.UI;

/// <summary>Applies built-in localization resources to a WPF resource dictionary.</summary>
public static class LocalizationManager
{
    internal const string LocalizationMarker = "Tarboosh.UI.LocalizationMarker";

    private static readonly IReadOnlyDictionary<string, string> English = new Dictionary<string, string>
    {
        ["Workspace.String.TabClose"] = "Close tab",
        ["Workspace.String.TabNew"] = "New tab",
        ["Workspace.String.TabAll"] = "All tabs",
        ["Workspace.String.TabStrip"] = "Workspace tabs",
        ["Workspace.String.TabReopenLastClosed"] = "Reopen closed tab",
        ["Workspace.String.TabCloseAll"] = "Close all tabs",
        ["Workspace.String.TabActivate"] = "Activate",
        ["Workspace.String.TabPin"] = "Pin tab",
        ["Workspace.String.TabUnpin"] = "Unpin tab",
        ["Workspace.String.TabStatusPinned"] = "Pinned",
        ["Workspace.String.TabStatusUnsaved"] = "Unsaved changes",
        ["Workspace.String.TabMoveToMain"] = "Move to main window",
        ["Workspace.String.WindowClose"] = "Close",
        ["Workspace.String.WindowMaximizeRestore"] = "Maximize or restore window",
        ["Workspace.String.WindowMinimize"] = "Minimize window",
        ["Workspace.String.ContentLoading"] = "Loading…",
        ["Workspace.String.ContentError"] = "Unable to load this tab.",
        ["Workspace.String.ContentEmpty"] = "No tab selected."
    };

    private static readonly IReadOnlyDictionary<string, string> Arabic = new Dictionary<string, string>
    {
        ["Workspace.String.TabClose"] = "إغلاق التبويبة",
        ["Workspace.String.TabNew"] = "تبويبة جديدة",
        ["Workspace.String.TabAll"] = "كل التبويبات",
        ["Workspace.String.TabStrip"] = "تبويبات مساحة العمل",
        ["Workspace.String.TabReopenLastClosed"] = "إعادة فتح آخر تبويبة مغلقة",
        ["Workspace.String.TabCloseAll"] = "إغلاق كل التبويبات",
        ["Workspace.String.TabActivate"] = "تنشيط",
        ["Workspace.String.TabPin"] = "تثبيت التبويبة",
        ["Workspace.String.TabUnpin"] = "إلغاء تثبيت التبويبة",
        ["Workspace.String.TabStatusPinned"] = "مثبتة",
        ["Workspace.String.TabStatusUnsaved"] = "تغييرات غير محفوظة",
        ["Workspace.String.TabMoveToMain"] = "نقل إلى النافذة الرئيسية",
        ["Workspace.String.WindowClose"] = "إغلاق",
        ["Workspace.String.WindowMaximizeRestore"] = "تكبير أو استعادة النافذة",
        ["Workspace.String.WindowMinimize"] = "تصغير النافذة",
        ["Workspace.String.ContentLoading"] = "جارٍ التحميل…",
        ["Workspace.String.ContentError"] = "تعذر تحميل محتوى هذه التبويبة.",
        ["Workspace.String.ContentEmpty"] = "لا توجد تبويبة محددة."
    };

    public static void ApplyLanguage(ResourceDictionary resources, WorkspaceLanguage language)
    {
        ArgumentNullException.ThrowIfNull(resources);

        var strings = language switch
        {
            WorkspaceLanguage.English => English,
            WorkspaceLanguage.Arabic => Arabic,
            _ => throw new ArgumentOutOfRangeException(nameof(language))
        };

        var dictionaries = resources.MergedDictionaries;
        for (var index = dictionaries.Count - 1; index >= 0; index--)
        {
            if (dictionaries[index].Contains(LocalizationMarker))
                dictionaries.RemoveAt(index);
        }

        var dictionary = new ResourceDictionary
        {
            [LocalizationMarker] = true
        };
        foreach (var pair in strings)
            dictionary[pair.Key] = pair.Value;

        dictionaries.Add(dictionary);
    }
}
