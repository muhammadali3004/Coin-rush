using UnityEngine;

/// <summary>
/// Kinematic runner at a fixed x. Jump (hold for higher, one air jump), slide under bars,
/// fast-fall when sliding in the air, blink while invincible after losing a life.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Jump")]
    public float groundY = -3f;
    public float gravity = 45f;
    public float jumpVelocity = 15f;
    [Tooltip("Gravity multiplier while rising with the button released (short hop).")]
    public float lowJumpGravityMultiplier = 1.6f;
    public int airJumps = 1;
    public float airJumpVelocityScale = 0.85f;
    public float jumpBufferTime = 0.12f;

    [Header("Slide")]
    public float slideDuration = 0.65f;
    public float fastFallSpeed = 22f;

    [Header("Collision")]
    public Vector2 hitboxSize = new Vector2(0.7f, 1.15f);
    public Vector2 slideHitboxSize = new Vector2(0.9f, 0.75f);

    [Header("Visual")]
    public Transform visual;
    public CharacterLook look;
    public SpriteRenderer shieldBubble;

    float vy;
    bool grounded = true;
    bool dead;
    bool slideQueued;
    int airJumpsLeft;
    float bufferTimer;
    float slideTimer;
    float invincibleTimer;
    const float HalfHeight = 0.575f;

    float floorY;           // ground, or the top of the sky platform under the feet
    bool launching;         // sky launch: full jump height regardless of the button
    float RestY => floorY + HalfHeight;
    public bool OnGround => grounded && floorY <= groundY + 0.01f;
    public bool IsSliding => slideTimer > 0f;
    public bool IsInvincible => invincibleTimer > 0f;

    public Rect Hitbox
    {
        get
        {
            if (IsSliding)
            {
                var c = (Vector2)transform.position + new Vector2(0f, slideHitboxSize.y * 0.5f - HalfHeight);
                return new Rect(c - slideHitboxSize * 0.5f, slideHitboxSize);
            }
            return new Rect((Vector2)transform.position - hitboxSize * 0.5f, hitboxSize);
        }
    }

    void Awake()
    {
        ApplyCharacter(SaveData.SelectedCharacter);
    }

    public void ApplyCharacter(int index)
    {
        if (look != null) look.Apply(GameData.Characters[Mathf.Clamp(index, 0, GameData.Characters.Length - 1)]);
    }

    public void ResetPlayer(float x)
    {
        floorY = groundY;
        launching = false;
        transform.position = new Vector3(x, RestY, 0f);
        vy = 0f;
        grounded = true;
        dead = false;
        slideQueued = false;
        airJumpsLeft = airJumps;
        bufferTimer = slideTimer = invincibleTimer = 0f;
        visual.localScale = Vector3.one;
        visual.localRotation = Quaternion.identity;
        ApplySquashOffset();
        look.SetAlpha(1f);
    }

    public void Jump() => bufferTimer = jumpBufferTime;

    /// <summary>Big jump up to the sky platforms.</summary>
    public void LaunchToSky(float velocity)
    {
        vy = velocity;
        grounded = false;
        launching = true;
        slideTimer = 0f;
        slideQueued = false;
        airJumpsLeft = AirJumps;
        visual.localScale = new Vector3(0.85f, 1.15f, 1f);
        Burst.Spawn(transform.position + new Vector3(0f, -HalfHeight, 0f), new Color(0.75f, 0.9f, 1f), 16, 5f, 0.25f, 0.5f);
    }

    [Header("Power-ups")]
    public float rocketY = 0.9f;
    public float bootsJumpScale = 1.22f;
    float trailTimer;

    public void Slide()
    {
        var gm0 = GameManager.Instance;
        if (gm0 != null && gm0.RocketActive) return;
        if (grounded)
        {
            slideTimer = slideDuration;
            Sfx.Play(Sfx.Id.Slide);
            if (gm0 != null) gm0.NoteSlide();
        }
        else
        {
            vy = Mathf.Min(vy, -fastFallSpeed);
            slideQueued = true;
        }
    }

    public void StartInvincible(float seconds) => invincibleTimer = Mathf.Max(invincibleTimer, seconds);

    public bool IsFalling => !grounded && vy < 0f;

    /// <summary>Bounce off an enemy's head (stomp).</summary>
    public void Bounce()
    {
        vy = jumpVelocity * 0.8f;
        grounded = false;
        airJumpsLeft = AirJumps;
        slideQueued = false;
        visual.localScale = new Vector3(0.9f, 1.1f, 1f);
    }

    public void Die()
    {
        dead = true;
        vy = 10f;
        look.SetAlpha(1f);
    }

    void LateUpdate()
    {
        var gm = GameManager.Instance;
        if (shieldBubble == null || gm == null) return;
        bool on = gm.ShieldActive && gm.State != GameState.Menu;
        shieldBubble.enabled = on;
        if (!on) return;
        float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.04f;
        shieldBubble.transform.localScale = Vector3.one * 1.9f * pulse;
        float a = gm.ShieldTimeLeft < 2.5f && Mathf.Sin(Time.time * 20f) < 0f ? 0.25f : 0.75f;
        shieldBubble.color = new Color(0.55f, 0.85f, 1f, a);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        float dt = Time.deltaTime;
        var pos = transform.position;

        switch (gm.State)
        {
            case GameState.Menu:
                // Jog in place while the menu world scrolls slowly.
                visual.localScale = Vector3.one;
                ApplySquashOffset();
                look.SetPose(Pose.Run, 0.6f);
                return;

            case GameState.GameOver:
            case GameState.Revive:
                if (dead && pos.y > -20f)
                {
                    vy -= gravity * dt;
                    pos.y += vy * dt;
                    transform.position = pos;
                    visual.Rotate(0f, 0f, 200f * dt);
                    look.SetPose(Pose.Hurt);
                }
                return;

            case GameState.Paused:
                return;
        }

        // ----- Playing -----
        if (gm.RocketActive)
        {
            // Fly at a fixed height: no obstacles, coin trail is spawned by the Spawner.
            slideTimer = 0f; slideQueued = false; bufferTimer = 0f;
            pos.y = Mathf.Lerp(pos.y, rocketY, 6f * dt);
            vy = 0f;
            grounded = false;
            airJumpsLeft = AirJumps;
            transform.position = pos;
            look.SetPose(Pose.Jump);
            visual.localScale = Vector3.Lerp(visual.localScale, Vector3.one, 18f * dt);
            visual.localRotation = Quaternion.Euler(0f, 0f, -8f);
            ApplySquashOffset();
            trailTimer -= dt;
            if (trailTimer <= 0f)
            {
                trailTimer = 0.04f;
                Burst.Spawn(pos + new Vector3(-0.2f, -HalfHeight, 0f), new Color(1f, Random.Range(0.45f, 0.8f), 0.15f), 2, 2.5f, 0.22f, 0.35f, -0.6f);
            }
            look.SetAlpha(1f);
            return;
        }
        visual.localRotation = Quaternion.identity;

        if (gm.BootsActive && !grounded)
        {
            trailTimer -= dt;
            if (trailTimer <= 0f) { trailTimer = 0.05f; Burst.Spawn(pos + new Vector3(0f, -HalfHeight, 0f), new Color(0.6f, 1f, 0.5f), 1, 1f, 0.16f, 0.35f); }
        }

        if (bufferTimer > 0f)
        {
            bufferTimer -= dt;
            if (TryJump()) bufferTimer = 0f;
        }

        if (slideTimer > 0f) slideTimer -= dt;

        // One-way sky platforms: the floor is the highest platform top below the feet.
        float feet = pos.y - HalfHeight;
        floorY = gm.spawner != null ? gm.spawner.FloorTop(pos.x, feet, groundY) : groundY;

        float g = gravity;
        if (vy <= 0f) launching = false;
        if (vy > 0f && !GameInput.Held() && !launching) g *= lowJumpGravityMultiplier;
        if (pos.y > RestY + 0.01f && grounded) grounded = false; // walked off an edge / after the rocket
        vy -= g * dt;
        pos.y += vy * dt;

        if (pos.y <= RestY)
        {
            if (!grounded)
            {
                visual.localScale = new Vector3(1.12f, 0.88f, 1f);
                if (slideQueued)
                {
                    slideTimer = slideDuration;
                    Sfx.Play(Sfx.Id.Slide);
                }
            }
            slideQueued = false;
            pos.y = RestY;
            vy = 0f;
            grounded = true;
            airJumpsLeft = AirJumps;
        }
        transform.position = pos;

        var target = IsSliding ? new Vector3(1f, 0.85f, 1f) : Vector3.one;
        if (IsSliding) look.SetPose(Pose.Slide);
        else if (!grounded) look.SetPose(vy > 0f ? Pose.Jump : Pose.Fall);
        else look.SetPose(Pose.Run, Mathf.Max(0.8f, gm.Speed / 7f));
        visual.localScale = Vector3.Lerp(visual.localScale, target, 18f * dt);
        ApplySquashOffset();

        if (invincibleTimer > 0f)
        {
            invincibleTimer -= dt;
            look.SetAlpha(invincibleTimer > 0f ? (Mathf.Sin(Time.time * 30f) > 0f ? 1f : 0.25f) : 1f);
        }
    }

    int AirJumps => GameManager.Instance != null && GameManager.Instance.BootsActive ? airJumps + 1 : airJumps;
    // Super jump boots; Zarina (character 3) always jumps a little higher.
    float JumpScale => (GameManager.Instance != null && GameManager.Instance.BootsActive ? bootsJumpScale : 1f) * (GameManager.Hero == 3 ? 1.1f : 1f);

    bool TryJump()
    {
        if (grounded)
        {
            vy = jumpVelocity * JumpScale;
            grounded = false;
        }
        else if (airJumpsLeft > 0)
        {
            airJumpsLeft--;
            vy = jumpVelocity * airJumpVelocityScale * JumpScale;
            Burst.Spawn(transform.position + new Vector3(0f, -HalfHeight, 0f), new Color(1f, 1f, 1f, 0.8f), 6, 2.5f, 0.18f, 0.35f, 0f);
        }
        else return false;
        if (GameManager.Instance != null) GameManager.Instance.NoteJump();

        slideTimer = 0f;
        slideQueued = false;
        visual.localScale = new Vector3(0.9f, 1.1f, 1f);
        Sfx.Play(Sfx.Id.Jump, 0.05f);
        return true;
    }

    // The sprite pivot is at the feet, so squashing keeps them on the ground.
    void ApplySquashOffset() => visual.localPosition = new Vector3(0f, -HalfHeight, 0f);
}
