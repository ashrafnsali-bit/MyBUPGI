using UnityEngine;

/// <summary>
/// Single source of truth for pausing the game world.
/// Both the in-game pause menu and browser overlays (group / chat drawer) use it so
/// they can never fight over <see cref="Time.timeScale"/> or leave the player
/// vulnerable while typing in a drawer.
/// </summary>
public static class GamePause
{
    public static bool MenuPaused { get; private set; }
    public static bool OverlayPaused { get; private set; }
    public static bool IsPaused { get { return MenuPaused || OverlayPaused; } }

    private static float savedTimeScale = 1f;
    private static bool savedAudioPause;

    /// <summary>True only while an actual run is in progress (not menu, not game over).</summary>
    public static bool GameplayActive
    {
        get
        {
            if (UIManager.instance == null || UIManager.IsStartOverlayActive) return false;
            if (GameManager.instance != null && GameManager.instance.isGameOver) return false;
            return true;
        }
    }

    public static void SetMenuPaused(bool paused)
    {
        if (paused && !GameplayActive) return;
        SetState(paused, OverlayPaused);
    }

    public static void SetOverlayPaused(bool paused)
    {
        // The start screen is already frozen. Ignoring overlays there avoids
        // accidentally resuming the world when the drawer is closed.
        if (paused && !GameplayActive) return;
        SetState(MenuPaused, paused);
    }

    private static void SetState(bool menu, bool overlay)
    {
        bool wasPaused = IsPaused;
        MenuPaused = menu;
        OverlayPaused = overlay;

        if (IsPaused == wasPaused) return;

        if (IsPaused)
        {
            savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            savedAudioPause = AudioListener.pause;
            AudioListener.pause = true;
        }
        else
        {
            AudioListener.pause = savedAudioPause;
            // When the run has ended (or we are back on the start screen) the world
            // must stay frozen; the respective screen owns the pause.
            float restore = savedTimeScale > 0f ? savedTimeScale : 1f;
            // Bullet-time may have expired while the menu was open (its timer is
            // realtime), so never restore a stale slow-motion scale.
            if (restore < 1f && (PlayerAbilities.instance == null || !PlayerAbilities.instance.isBulletTimeActive))
                restore = 1f;
            Time.timeScale = GameplayActive ? restore : 0f;
        }
    }

    /// <summary>Hard reset for scene reloads. Does not touch the start-screen freeze.</summary>
    public static void ResetState()
    {
        MenuPaused = false;
        OverlayPaused = false;
        savedTimeScale = 1f;
        savedAudioPause = false;
        AudioListener.pause = false;
    }
}
