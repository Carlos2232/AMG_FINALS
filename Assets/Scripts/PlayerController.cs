using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerController
{
    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly float speed;
    private readonly float gravity;
    private readonly float jumpForce;

    private Vector3 position;
    private Vector3 velocity;
    private bool isGrounded;
    private int facingDirection = 1;

    // Powerup States
    public float MaxHP { get; } = 100f;
    public float CurrentHP { get; private set; } = 100f;
    public int Lives { get; private set; } = 3;
    public bool HasFirePower { get; private set; }
    public bool IsInvincible => invincibilityTimer > 0f;
    public bool HasWon { get; private set; }

    private float invincibilityTimer = 0f;
    private float hurtCooldown = 0f;
    private float fireCooldown = 0f;

    private const float AscentGravityMultiplier = 2.2f;
    private const float DescentGravityMultiplier = 0.45f;

    public PlayerController(BoxWorld world, PlayerCameraFollow cameraFollow, Vector3 startPosition, float speed, float gravity, float jumpForce = 18f)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;
        this.speed = speed;
        this.gravity = gravity;
        this.jumpForce = jumpForce;
        position = startPosition;
    }

    public void Tick(float deltaTime)
    {
        if (HasWon) return;

        UpdateTimers(deltaTime);
        HandleJumpInput();
        HandleFireballInput();
        ApplyGravity(deltaTime);
        MoveHorizontal(deltaTime);
        MoveVertical(deltaTime);

        if (position.y < -15f)
        {
            LoseLifeOrRestart();
            return;
        }

        // Visuals during Invincibility
        float pulse = IsInvincible ? (1f + Mathf.Sin(Time.time * 20f) * 0.12f) : 1f;
        Vector3 visualScale = Vector3.one * pulse;
        Vector3 visualOffset = new Vector3(0f, (pulse - 1f) * 0.5f, 0f);

        world.MovePlayer(position + visualOffset, visualScale);
        cameraFollow?.SetPlayerPosition(position);
    }

    private void UpdateTimers(float deltaTime)
    {
        if (invincibilityTimer > 0f) invincibilityTimer -= deltaTime;
        if (hurtCooldown > 0f) hurtCooldown -= deltaTime;
        if (fireCooldown > 0f) fireCooldown -= deltaTime;

        if (CurrentHP < MaxHP)
        {
            CurrentHP = Mathf.Min(MaxHP, CurrentHP + 1f * deltaTime);
        }
    }

    private void HandleJumpInput()
    {
        if (isGrounded && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)))
        {
            velocity.y = jumpForce;
            isGrounded = false;
        }
    }

    private void HandleFireballInput()
    {
        if (HasFirePower && fireCooldown <= 0f && (Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0)))
        {
            Vector3 spawnPos = position + new Vector3(facingDirection * 0.9f, 0f, 0f);
            world.SpawnFireball(spawnPos, facingDirection);
            fireCooldown = 0.35f;
        }
    }

    private void ApplyGravity(float deltaTime)
    {
        if (isGrounded)
        {
            velocity.y = 0;
        }
        else
        {
            float currentGravity = velocity.y > 0 ? gravity * AscentGravityMultiplier : gravity * DescentGravityMultiplier;
            velocity.y -= currentGravity * deltaTime;
        }
    }

    private void MoveHorizontal(float deltaTime)
    {
        float input = 0;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input -= 1;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input += 1;

        if (input != 0) facingDirection = (int)Mathf.Sign(input);

        float currentSpeed = isGrounded ? speed : speed * 0.5f;

        Vector3 target = position;
        target.x += input * currentSpeed * deltaTime;

        if (!ResolveCollisions(target, isVerticalMove: false))
        {
            position.x = target.x;
        }
    }

    private void MoveVertical(float deltaTime)
    {
        Vector3 target = position;
        target.y += velocity.y * deltaTime;

        if (ResolveCollisions(target, isVerticalMove: true))
        {
            if (velocity.y < 0) isGrounded = true;
            velocity.y = 0;
        }
        else
        {
            position.y = target.y;
            isGrounded = false;
        }
    }

    private bool ResolveCollisions(Vector3 proposedPosition, bool isVerticalMove)
    {
        if (!CollisionManager.Instance.CheckCollision(world.PlayerId, proposedPosition, out List<int> hitIds))
            return false;

        bool blockedBySolid = false;

        foreach (int id in hitIds)
        {
            BoxType type = world.GetBoxType(id);
            
            if (type == BoxType.PowerupFireball)
            {
                HasFirePower = true;
                world.CollectPowerup(id);
                continue;
            }
            if (type == BoxType.PowerupExtraLife)
            {
                Lives++;
                CurrentHP = MaxHP;
                world.CollectPowerup(id);
                continue;
            }
            if (type == BoxType.PowerupInvincibility)
            {
                invincibilityTimer = 8f;
                world.CollectPowerup(id);
                continue;
            }

            if (type == BoxType.Goal)
            {
                HasWon = true;
                return false;
            }

            // Fireball
            if (type == BoxType.FireballProjectile)
            {
                continue;
            }

            // Invincibility
            if (IsInvincible && (type == BoxType.Enemy || type == BoxType.Instakill))
            {
                if (type == BoxType.Enemy) world.KillEnemy(id);
                continue;
            }

            // Enemy Stomp from above and Take damage)
            if (type == BoxType.Enemy)
            {
                if (isVerticalMove && velocity.y < 0)
                {
                    world.KillEnemy(id);
                    velocity.y = jumpForce * 0.7f;
                    isGrounded = false;
                    return false;
                }
                else
                {
                    TakeDamage(25f);
                    blockedBySolid = true;
                }
                continue;
            }

            // Hazards
            if (type == BoxType.Instakill)
            {
                LoseLifeOrRestart();
                return true;
            }

            // Reward box like how in mario does it (it looks cool)
            if (type == BoxType.RewardBox)
            {
                if (isVerticalMove && velocity.y > 0)
                {
                    world.TriggerRewardBox(id);
                }
                blockedBySolid = true;
                continue;
            }

            // Obstacles
            blockedBySolid = true;
        }

        return blockedBySolid;
    }

    private void TakeDamage(float amount)
    {
        if (hurtCooldown > 0f || IsInvincible) return;

        CurrentHP -= amount;
        hurtCooldown = 1f;
        HasFirePower = false;

        if (CurrentHP <= 0f)
        {
            LoseLifeOrRestart();
        }
    }

    private void LoseLifeOrRestart()
    {
        Lives--;
        if (Lives > 0)
        {
            CurrentHP = MaxHP;
            position = new Vector3(0f, 1f, position.z);
            velocity = Vector3.zero;
            hurtCooldown = 1.5f;
        }
        else
        {
            Object.Destroy(CollisionManager.Instance.gameObject);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}