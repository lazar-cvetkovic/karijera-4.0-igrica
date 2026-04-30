using UnityEngine;

public class GameManager : SingletonPersistent<GameManager>
{
    public enum GameState { Playing, GameOver, SkillTree }

    public GameState CurrentState { get; private set; }

    private void Start()
    {
        StartNewGame();
    }

    public void StartNewGame()
    {
        PlayerStatsManager.Instance.ResetForNewGame();
        PlayerStatsManager.Instance.GrantStartingResources();
        CurrentState = GameState.Playing;

        BlockSpawner spawner = FindObjectOfType<BlockSpawner>();
        if (spawner != null)
        {
            spawner.RegenerateIsland();
        }

        GameEvents.RaiseGameStarted();
    }

    public void StartGameOver()
    {
        if (CurrentState != GameState.Playing)
            return;

        CurrentState = GameState.GameOver;
        GameEvents.RaiseGameOver();

        CurrentState = GameState.SkillTree;
        GameEvents.RaiseSkillTreeOpened();
    }
}
