using System;

public static class GameEvents
{
    public static event Action GameStarted;
    public static event Action GameOver;
    public static event Action SkillTreeOpened;
    public static event Action<int> AmmoChanged;

    public static void RaiseGameStarted() => GameStarted?.Invoke();
    public static void RaiseGameOver() => GameOver?.Invoke();
    public static void RaiseSkillTreeOpened() => SkillTreeOpened?.Invoke();
    public static void RaiseAmmoChanged(int currentAmmo) => AmmoChanged?.Invoke(currentAmmo);
}
