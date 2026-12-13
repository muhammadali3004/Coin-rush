// Starts a run via the Play button and plays automatically: jumps over ground obstacles, slides under ceilings.
// Captures nothing itself; returns a summary. Args via globals are not available, so duration is fixed.
var ui = UnityEngine.Object.FindAnyObjectByType<UIManager>();
var gm = GameManager.Instance;
gm.player.lowJumpGravityMultiplier = 1f; // simulate holding the button
ui.playButton.onClick.Invoke();
int jumps = 0, slides = 0, hits = 0, lastLives = gm.Lives, maxZone = 0, maxLives = gm.Lives;
float start = UnityEngine.Time.realtimeSinceStartup;
while (gm.State == GameState.Playing && UnityEngine.Time.realtimeSinceStartup - start < 40f)
{
    float px = gm.player.transform.position.x;
    foreach (UnityEngine.Transform c in gm.spawner.transform)
    {
        if (!c.gameObject.activeSelf || c.name != "Obstacle") continue;
        var sr = c.GetComponent<UnityEngine.SpriteRenderer>();
        float halfW = sr.drawMode == UnityEngine.SpriteDrawMode.Simple ? c.localScale.x * 0.5f : sr.size.x * 0.5f;
        float halfH = sr.drawMode == UnityEngine.SpriteDrawMode.Simple ? c.localScale.y * 0.5f : sr.size.y * 0.5f;
        float bottom = c.position.y - halfH;
        float dx = c.position.x - halfW - px;
        if (dx <= 0f || dx > gm.Speed * 0.25f) continue;
        if (bottom > -2.2f && bottom < -1.8f) { if (!gm.player.IsSliding) { gm.player.Slide(); slides++; } }
        else if (bottom < -2.5f && gm.player.transform.position.y < -2.3f) { gm.player.Jump(); jumps++; }
        break;
    }
    if (gm.Lives < lastLives) hits++;
    lastLives = gm.Lives;
    if (gm.Lives > maxLives) maxLives = gm.Lives;
    if (gm.ZoneIndex > maxZone) maxZone = gm.ZoneIndex;
    int f = UnityEngine.Time.frameCount; await Wait.Until(() => UnityEngine.Time.frameCount > f);
}
gm.player.lowJumpGravityMultiplier = 1.6f;
return $"state={gm.State} dist={gm.Distance:F0} speed={gm.Speed:F1} zone={maxZone} coins={gm.Coins} lives={gm.Lives} maxLives={maxLives} jumps~{jumps} slides~{slides} hitsSurvived={hits} wallet={SaveData.Wallet} xp={SaveData.Xp} level={SaveData.Level}";
