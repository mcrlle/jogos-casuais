/// DOIS BUILDS pro grupo testar (Olavo, 2026-12-04).
/// TROCAR NA UNITY: menu do topo "Street Kitty" > "v0.2" ou "v0.2-radical" (segue BuildProfile.Version)
/// (liga/desliga o simbolo BUILD_FUN nas Player Settings; a Unity recompila sozinha).
/// O simbolo manteve o nome antigo (BuildNow se chamava BuildFun) pra nao trocar de build sozinho.
///
/// - Principal (antes "BuildFuture"): a versao principal do jogo.
///   Descidas a cada ~12 s.
/// - BuildNow: prototipo louco e divertido, mais radical. Descidas a cada ~5 s.
///
///
/// O nome do perfil aparece no canto do menu do jogo (GameMenu), pra quem testa saber qual e.
public static class BuildProfile
{
    public enum Kind { Main, Now }

#if BUILD_FUN
    public const Kind Current = Kind.Now;
#else
    public const Kind Current = Kind.Main;
#endif

    public static bool Now => Current == Kind.Now;
    // versao que aparece no canto de baixo a esquerda do menu (trocar aqui a cada playtest)
    public const string Version = "v0.2";
    public static string Name => Now ? Version + "-radical" : Version;
}
