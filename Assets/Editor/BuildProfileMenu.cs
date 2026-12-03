using System.Linq;
using UnityEditor;
using UnityEditor.Build;

/// Menu "Street Kitty" no topo da Unity pra trocar entre BuildNow e a versao principal (ver BuildProfile).
/// Liga/desliga o simbolo BUILD_FUN em PC, Android e iOS. A Unity recompila sozinha.
public static class BuildProfileMenu
{
    const string Symbol = "BUILD_FUN";
    const string NowPath = "Street Kitty/" + BuildProfile.Version + "-radical";
    const string MainPath = "Street Kitty/" + BuildProfile.Version;

    static readonly NamedBuildTarget[] Targets =
        { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS };

    static bool IsNow()
    {
        var cur = NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
        return PlayerSettings.GetScriptingDefineSymbols(cur).Split(';').Contains(Symbol);
    }

    static void Set(bool now)
    {
        foreach (var t in Targets)
        {
            var list = PlayerSettings.GetScriptingDefineSymbols(t)
                .Split(';').Where(s => s.Length > 0 && s != Symbol).ToList();
            if (now) list.Add(Symbol);
            PlayerSettings.SetScriptingDefineSymbols(t, string.Join(";", list));
        }
        UnityEngine.Debug.Log($"[Build] Agora: {(now ? BuildProfile.Version + "-radical" : BuildProfile.Version)} (recompilando...)");
    }

    [MenuItem(NowPath)] static void SetNow() => Set(true);
    [MenuItem(MainPath)] static void SetMain() => Set(false);

    // marquinha no item que esta ativo
    [MenuItem(NowPath, true)] static bool CheckNow() { Menu.SetChecked(NowPath, IsNow()); return true; }
    [MenuItem(MainPath, true)] static bool CheckMain() { Menu.SetChecked(MainPath, !IsNow()); return true; }
}
