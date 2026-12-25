using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelRunTracker : MonoBehaviour
{
    private static LevelRunTracker instance;

    private string playerName;
    private double startedAt;
    private bool runCompleted;

    public static LevelRunTracker Instance => instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        startedAt = Time.realtimeSinceStartupAsDouble;
    }

    private void Start()
    {
        playerName = PlayerPrefs.GetString(LocalLeaderboard.PendingPlayerNameKey, "Player");
        PlayerPrefs.DeleteKey(LocalLeaderboard.PendingPlayerNameKey);
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public void CompleteRun()
    {
        if (runCompleted)
            return;

        runCompleted = true;
        PlayerHitHandler playerHealth = Object.FindFirstObjectByType<PlayerHitHandler>();
        Shoot playerShoot = Object.FindFirstObjectByType<Shoot>();
        int remainingHealth = playerHealth != null ? playerHealth.RemainingHealth : 0;
        int shotsFired = playerShoot != null ? playerShoot.BulletsFired : 0;
        float elapsedSeconds = (float)(Time.realtimeSinceStartupAsDouble - startedAt);

        LocalLeaderboard.RecordVictory(playerName, remainingHealth, elapsedSeconds, shotsFired);
    }
}

internal static class LeaderboardRuntimeBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void SubscribeToSceneLoads()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Menu" && Object.FindFirstObjectByType<LeaderboardMenuController>() == null)
            new GameObject("LeaderboardMenuController").AddComponent<LeaderboardMenuController>();

        if (scene.name == "Level" && Object.FindFirstObjectByType<LevelRunTracker>() == null)
            new GameObject("LevelRunTracker").AddComponent<LevelRunTracker>();
    }
}